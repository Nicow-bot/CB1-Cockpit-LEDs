// Textes de la page en français, anglais et espagnol. Pour ajouter une langue : une colonne de plus dans chaque ligne.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace PxnCb1
{
    public static class Loc
    {
        public static readonly string[] Codes = { "fr", "en", "es" };
        public static readonly string[] Names = { "Français", "English", "Español" };
        static int lang;

        static Loc() { Set("auto"); }   // the device tab can be shown while the plugin is disabled
        public static int Current { get { return lang; } }

        public static void Set(string code)
        {
            if (string.IsNullOrEmpty(code) || code == "auto")
                code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            int i = Array.IndexOf(Codes, code);
            lang = i >= 0 ? i : 1;   // langue inconnue : anglais
        }

        public static string T(string key)
        {
            string[] v;
            if (S.TryGetValue(key, out v)) return v[lang];
            return key;
        }

        public static string F(string key, object a) { return string.Format(T(key), a); }

        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>
        {
            { "connected", new[] { "● CB1 connecté", "● CB1 connected", "● CB1 conectado" } },
            { "notfound", new[] { "● CB1 non trouvé : branche-le, nouvel essai toutes les 3 s", "● CB1 not found: plug it in, retrying every 3 s", "● CB1 no encontrado: conéctalo, reintento cada 3 s" } },
            { "language", new[] { "Langue : ", "Language: ", "Idioma: " } },
            { "sep", new[] { " : ", ": ", ": " } },
            { "auto", new[] { "Automatique", "Automatic", "Automático" } },
            { "reactions", new[] { "Réactions aux boutons", "Button reactions", "Reacciones a los botones" } },
            { "reactHelp", new[] { "Clique sur une commande du boîtier pour lui donner une couleur et une animation. Quand tu utilises une vraie commande, elle s'allume ici.", "Click a control on the box to give it a colour and an animation. When you use a real control, it lights up here.", "Haz clic en un control de la caja para darle un color y una animación. Cuando usas un control real, se ilumina aquí." } },
            { "legend", new[] { "Blanc : appuyé   •   Contour rouge : enclenché / position actuelle   •   Pastille : réaction configurée", "White: pressed   •   Red outline: engaged / current position   •   Dot: reaction set", "Blanco: pulsado   •   Contorno rojo: activado / posición actual   •   Punto: reacción configurada" } },
            { "reactOn", new[] { "Réactions aux boutons activées", "Button reactions enabled", "Reacciones a los botones activadas" } },
            { "lastCtl", new[] { "Dernier contrôle : ", "Last control: ", "Último control: " } },
            { "lastNone", new[] { "(utilise une commande du CB1)", "(use a control on the CB1)", "(usa un control del CB1)" } },
            { "toggleOn", new[] { "Réaction « Bascule » allumée : {0}. Elle passe par-dessus l'effet et les couleurs du jeu : rappuie sur la commande pour l'éteindre.", "Toggle reaction on: {0}. It overrides the effect and game colours: press the control again to turn it off.", "Reacción «Alternar» encendida: {0}. Se superpone al efecto y a los colores del juego: vuelve a pulsar el control para apagarla." } },
            { "toggleOff", new[] { "Éteindre", "Turn off", "Apagar" } },
            { "noRules", new[] { "Aucune réaction pour l'instant.", "No reactions yet.", "Ninguna reacción por ahora." } },
            { "baseColor", new[] { "Couleur de base", "Base colour", "Color base" } },
            { "pickShort", new[] { "Choisir…", "Choose…", "Elegir…" } },
            { "brightness", new[] { "Luminosité", "Brightness", "Brillo" } },
            { "effect", new[] { "Effet", "Effect", "Efecto" } },
            { "speed", new[] { "Vitesse de l'effet", "Effect speed", "Velocidad del efecto" } },
            { "shown", new[] { "couleur affichée en ce moment sur le CB1", "colour currently shown on the CB1", "color mostrado ahora en el CB1" } },
            { "game", new[] { "Couleurs selon le jeu", "Game colours", "Colores según el juego" } },
            { "gameOn", new[] { "Activer (avec tous les jeux reconnus par SimHub)", "Enable (works with every game SimHub supports)", "Activar (con todos los juegos compatibles con SimHub)" } },
            { "gameHelp", new[] { "Clique sur une pastille pour changer sa couleur, sur ▶ pour l'essayer sur le CB1.", "Click a swatch to change its colour, ▶ to try it on the CB1.", "Haz clic en una muestra para cambiar su color, en ▶ para probarlo en el CB1." } },
            { "demo", new[] { "Démo complète (25 s, sans jeu)", "Full demo (25 s, no game needed)", "Demo completa (25 s, sin juego)" } },
            { "try", new[] { "Essayer sur le CB1", "Try it on the CB1", "Probar en el CB1" } },
            { "demoRunning", new[] { "Démo en cours…", "Demo running…", "Demo en curso…" } },
            { "waitSimhub", new[] { "En attente des données de SimHub.", "Waiting for SimHub data.", "Esperando datos de SimHub." } },
            { "gameDetected", new[] { "Jeu détecté : ", "Game detected: ", "Juego detectado: " } },
            { "noGame", new[] { "Aucun jeu en cours.", "No game running.", "Ningún juego en curso." } },
            { "noGameLast", new[] { "Aucun jeu en cours (dernier jeu : {0}).", "No game running (last game: {0}).", "Ningún juego en curso (último juego: {0})." } },
            { "layers", new[] { "Les couleurs du jeu passent par-dessus l'effet de base, et les réactions aux boutons par-dessus les couleurs du jeu. Les démos lancées ici passent devant tout.", "Game colours override the base effect, and button reactions override game colours. Demos started here show on top of everything.", "Los colores del juego se superponen al efecto base y las reacciones a los botones, a los colores del juego. Las demos lanzadas aquí se muestran por encima de todo." } },
            { "fb.idea", new[] { "Proposer une idée", "Suggest an idea", "Proponer una idea" } },
            { "fb.rate", new[] { "★ Mettre une note", "★ Rate it", "★ Valorar" } },
            { "fb.ideaTip", new[] { "Ouvre la discussion du plugin sur OverTake dans ton navigateur", "Opens the plugin's discussion on OverTake in your browser", "Abre la discusión del plugin en OverTake en tu navegador" } },
            { "fb.rateTip", new[] { "Ouvre la page du plugin sur OverTake dans ton navigateur", "Opens the plugin's page on OverTake in your browser", "Abre la página del plugin en OverTake en tu navegador" } },
            { "disclaimer", new[] { "Projet indépendant, non affilié à PXN.", "Independent project, not affiliated with PXN.", "Proyecto independiente, sin afiliación con PXN." } },

            { "tab.box", new[] { "Boîtier", "Box", "Caja" } },
            { "edit", new[] { "Modifier", "Edit", "Editar" } },
            { "paused", new[] { "En pause : la source des effets est « Appareil SimHub uniquement » (onglet Boîtier).", "Paused: the effects source is \"SimHub device only\" (Box tab).", "En pausa: el origen de los efectos es «Solo el dispositivo SimHub» (pestaña Caja)." } },
            { "g.race", new[] { "Course", "Race", "Carrera" } },
            { "g.car", new[] { "Voiture", "Car", "Coche" } },
            { "flagsOn", new[] { "Afficher les drapeaux", "Show the flags", "Mostrar las banderas" } },
            { "flagsHelp", new[] { "Le drapeau rouge et le noir passent avant les autres. Le noir (en alternance avec du blanc) s'affiche 8 s, le blanc 6 s et le vert 3 s : certains jeux les laissent sortis tout un tour, ils cacheraient le reste.", "The red and black flags come before the others. The black one (alternating with white) shows for 8 s, the white one 6 s and the green one 3 s: some games keep them out for a whole lap, which would hide everything else.", "Las banderas roja y negra van antes que las demás. La negra (alternando con blanco) se muestra 8 s, la blanca 6 s y la verde 3 s: algunos juegos las dejan fuera toda una vuelta y taparían lo demás." } },
            { "f.all", new[] { "Tous à la suite", "All in a row", "Todas seguidas" } },
            { "f.Yellow", new[] { "Jaune", "Yellow", "Amarilla" } },
            { "f.Blue", new[] { "Bleu", "Blue", "Azul" } },
            { "f.Checkered", new[] { "Damier", "Chequered", "A cuadros" } },
            { "f.FlagRed", new[] { "Rouge", "Red", "Roja" } },
            { "f.FlagBlack", new[] { "Noir", "Black", "Negra" } },
            { "f.FlagWhite", new[] { "Blanc", "White", "Blanca" } },
            { "f.FlagGreen", new[] { "Vert", "Green", "Verde" } },
            { "ov.labels", new[] { "Étiquettes", "Labels", "Etiquetas" } },
            { "ov.look", new[] { "Taille et position", "Size and position", "Tamaño y posición" } },

            { "source", new[] { "Source des effets", "Effects source", "Origen de los efectos" } },
            { "src.Plugin", new[] { "Ce plugin uniquement", "This plugin only", "Solo este plugin" } },
            { "src.Device", new[] { "Appareil SimHub uniquement", "SimHub device only", "Solo el dispositivo SimHub" } },
            { "src.Combined", new[] { "Combiné (appareil SimHub + ce plugin)", "Combined (SimHub device + this plugin)", "Combinado (dispositivo SimHub + este plugin)" } },
            { "srcHelp.Plugin", new[] { "Uniquement les couleurs, les couleurs du jeu et les réactions de ce plugin. Les effets réglés sur l'appareil PXN CB1 dans SimHub sont ignorés.", "This plugin's colours, game colours and button reactions only. Effects set on the PXN CB1 device in SimHub are ignored.", "Solo los colores, los colores del juego y las reacciones de este plugin. Los efectos configurados en el dispositivo PXN CB1 de SimHub se ignoran." } },
            { "srcHelp.Device", new[] { "Le CB1 affiche les effets réglés sur l'appareil PXN CB1 dans SimHub (Devices › PXN CB1 › LEDs). Les couleurs du jeu et les réactions aux boutons de ce plugin sont en pause. Tant que SimHub ne pilote pas l'appareil, la couleur de base s'affiche.", "The CB1 shows the effects set on the PXN CB1 device in SimHub (Devices › PXN CB1 › LEDs). This plugin's game colours and button reactions are paused. While SimHub is not driving the device, the base colour is shown.", "El CB1 muestra los efectos configurados en el dispositivo PXN CB1 de SimHub (Devices › PXN CB1 › LEDs). Los colores del juego y las reacciones a los botones de este plugin quedan en pausa. Mientras SimHub no controla el dispositivo, se muestra el color base." } },
            { "srcHelp.Combined", new[] { "Quand un effet de l'appareil PXN CB1 dans SimHub allume la LED, il remplace l'effet de base. Les couleurs du jeu et les réactions aux boutons de ce plugin passent toujours par-dessus.", "When an effect of the PXN CB1 device in SimHub lights the LED, it replaces the base effect. This plugin's game colours and button reactions still show on top.", "Cuando un efecto del dispositivo PXN CB1 de SimHub enciende el LED, sustituye al efecto base. Los colores del juego y las reacciones a los botones de este plugin siguen mostrándose por encima." } },
            { "sh.live", new[] { "● Appareil SimHub : relié, couleur actuelle {0}", "● SimHub device: linked, current colour {0}", "● Dispositivo SimHub: vinculado, color actual {0}" } },
            { "sh.dark", new[] { "● Appareil SimHub : relié, aucun effet allumé pour l'instant", "● SimHub device: linked, no effect lit right now", "● Dispositivo SimHub: vinculado, ningún efecto encendido ahora" } },
            { "sh.idle", new[] { "● Appareil SimHub : ajouté, mais SimHub ne le pilote pas (appareil désactivé ?)", "● SimHub device: added, but SimHub is not driving it (device disabled?)", "● Dispositivo SimHub: añadido, pero SimHub no lo controla (¿dispositivo desactivado?)" } },
            { "sh.fail", new[] { "● Appareil SimHub : ajouté, mais ce plugin ne peut pas s'y brancher avec cette version de SimHub.", "● SimHub device: added, but this plugin cannot attach to it with this SimHub version.", "● Dispositivo SimHub: añadido, pero este plugin no puede conectarse a él con esta versión de SimHub." } },
            { "sh.add", new[] { "● Appareil SimHub : pas encore ajouté. Dans SimHub › Devices, ajoute « PXN CB1 », puis règle ses effets dans son onglet LEDs.", "● SimHub device: not added yet. In SimHub › Devices, add \"PXN CB1\", then set its effects in its LEDs tab.", "● Dispositivo SimHub: aún no añadido. En SimHub › Devices, añade «PXN CB1» y configura sus efectos en su pestaña LEDs." } },
            { "sh.restart", new[] { "● Appareil SimHub : redémarre SimHub une fois pour que « PXN CB1 » apparaisse dans Devices.", "● SimHub device: restart SimHub once so that \"PXN CB1\" appears under Devices.", "● Dispositivo SimHub: reinicia SimHub una vez para que «PXN CB1» aparezca en Devices." } },
            { "sh.noWrite", new[] { "● Appareil SimHub : impossible d'écrire sa définition dans le dossier DevicesDefinitions\\User de SimHub (droits d'accès ?). Le reste du plugin fonctionne.", "● SimHub device: its definition could not be written to SimHub's DevicesDefinitions\\User folder (access rights?). The rest of the plugin works.", "● Dispositivo SimHub: no se pudo escribir su definición en la carpeta DevicesDefinitions\\User de SimHub (¿permisos?). El resto del plugin funciona." } },
            { "sh.unknown", new[] { "● Appareil SimHub : non disponible (SimHub 9.11.8 ou plus récent nécessaire).", "● SimHub device: not available (needs SimHub 9.11.8 or later).", "● Dispositivo SimHub: no disponible (requiere SimHub 9.11.8 o posterior)." } },
            { "devTabIntro", new[] { "Choisis ici si le CB1 affiche les effets réglés sur cet appareil (onglet LEDs), les couleurs du plugin CB1 Cockpit LEDs, ou les deux. Le reste se règle dans la page du plugin.", "Choose here whether the CB1 shows the effects set on this device (LEDs tab), the CB1 Cockpit LEDs plugin's colours, or both. Everything else is on the plugin's page.", "Elige aquí si el CB1 muestra los efectos configurados en este dispositivo (pestaña LEDs), los colores del plugin CB1 Cockpit LEDs o ambos. Todo lo demás está en la página del plugin." } },
            { "devTabNoPlugin", new[] { "Le plugin CB1 Cockpit LEDs n'est pas actif : active-le dans les réglages des plugins de SimHub.", "The CB1 Cockpit LEDs plugin is not running: enable it in SimHub's plugin settings.", "El plugin CB1 Cockpit LEDs no está activo: actívalo en los ajustes de plugins de SimHub." } },

            { "GStart", new[] { "Feux de départ", "Start lights", "Semáforo de salida" } },
            { "GPit", new[] { "Limiteur des stands", "Pit limiter", "Limitador de boxes" } },
            { "GFlags", new[] { "Drapeaux", "Flags", "Banderas" } },
            { "GBlink", new[] { "Clignotants et warnings", "Turn signals and hazards", "Intermitentes y warnings" } },
            { "GAbsTc", new[] { "ABS / antipatinage", "ABS / traction control", "ABS / control de tracción" } },
            { "GFuel", new[] { "Alerte carburant", "Low fuel warning", "Alerta de combustible" } },
            { "GPark", new[] { "Frein de parc", "Parking brake", "Freno de mano" } },
            { "GSpot", new[] { "Voiture à côté (spotter)", "Car alongside (spotter)", "Coche al lado (spotter)" } },
            { "GShift", new[] { "Shift light (monter un rapport)", "Shift light (time to shift up)", "Shift light (subir una marcha)" } },
            { "shiftAt", new[] { "S'allume à {0} % de la zone rouge", "Lights up at {0} % of the redline", "Se enciende al {0} % de la zona roja" } },
            { "shiftHelp", new[] { "Tout le boîtier prend cette couleur quand il est temps de passer le rapport supérieur. La zone rouge est celle de la voiture dans SimHub : tu peux la changer dans les réglages de voiture de SimHub. Rien ne s'allume sur le dernier rapport. Les drapeaux, le limiteur et le spotter passent avant.", "The whole box takes this colour when it is time to shift up. The redline is the one SimHub has for the car: you can change it in SimHub's car settings. Nothing lights up in the last gear. Flags, pit limiter and spotter come first.", "Toda la caja toma este color cuando hay que subir de marcha. La zona roja es la que SimHub tiene para el coche: puedes cambiarla en los ajustes de coche de SimHub. No se enciende en la última marcha. Las banderas, el limitador y el spotter tienen prioridad." } },
            { "GDrs", new[] { "DRS disponible", "DRS available", "DRS disponible" } },
            { "GEngine", new[] { "Contact mis, moteur éteint", "Ignition on, engine off", "Contacto dado, motor apagado" } },

            { "c.StartSet", new[] { "feux rouges", "red lights", "luces rojas" } },
            { "c.StartGo", new[] { "départ", "go", "salida" } },
            { "c.Pit", new[] { "limiteur", "limiter", "limitador" } },
            { "c.Yellow", new[] { "drapeau jaune", "yellow flag", "bandera amarilla" } },
            { "c.Blue", new[] { "drapeau bleu", "blue flag", "bandera azul" } },
            { "c.Checkered", new[] { "damier", "chequered flag", "bandera a cuadros" } },
            { "c.Blink", new[] { "clignotants", "turn signals", "intermitentes" } },
            { "c.Abs", new[] { "ABS", "ABS", "ABS" } },
            { "c.Tc", new[] { "antipatinage", "traction control", "control de tracción" } },
            { "c.Fuel", new[] { "carburant", "fuel", "combustible" } },
            { "c.Park", new[] { "frein de parc", "parking brake", "freno de mano" } },
            { "c.FlagRed", new[] { "drapeau rouge", "red flag", "bandera roja" } },
            { "c.FlagBlack", new[] { "drapeau noir (en alternance avec du blanc)", "black flag (alternates with white)", "bandera negra (alterna con blanco)" } },
            { "c.FlagWhite", new[] { "drapeau blanc", "white flag", "bandera blanca" } },
            { "c.FlagGreen", new[] { "drapeau vert", "green flag", "bandera verde" } },
            { "c.Spot", new[] { "voiture à côté", "car alongside", "coche al lado" } },
            { "c.Shift", new[] { "shift light", "shift light", "shift light" } },
            { "c.Drs", new[] { "DRS disponible", "DRS available", "DRS disponible" } },
            { "c.Engine", new[] { "moteur à démarrer", "engine to start", "motor por arrancar" } },

            { "fx.Fixe", new[] { "Fixe", "Static", "Fijo" } },
            { "fx.Respiration", new[] { "Respiration", "Breathing", "Respiración" } },
            { "fx.Arc-en-ciel", new[] { "Arc-en-ciel", "Rainbow", "Arcoíris" } },
            { "fx.Clignotement", new[] { "Clignotement", "Blink", "Parpadeo" } },

            { "a.Flash", new[] { "Flash", "Flash", "Destello" } },
            { "a.Pulsation", new[] { "Pulsation", "Pulse", "Pulso" } },
            { "a.Maintien", new[] { "Maintien", "Hold", "Mantener" } },
            { "a.Clignote tant qu'actif", new[] { "Clignote tant qu'actif", "Blink while active", "Parpadea mientras está activo" } },
            { "a.Bascule", new[] { "Bascule", "Toggle", "Alternar" } },
            { "h.Flash", new[] { "Un bref éclair (0,3 s) à chaque appui.", "A short flash (0.3 s) on each press.", "Un destello breve (0,3 s) en cada pulsación." } },
            { "h.Pulsation", new[] { "Clignote vite pendant environ 1 s à chaque appui.", "Blinks quickly for about 1 s on each press.", "Parpadea rápido durante 1 s en cada pulsación." } },
            { "h.Maintien", new[] { "La couleur reste tant que la commande est active (bouton enfoncé, interrupteur en position…).", "The colour stays while the control is active (button held, switch in position…).", "El color se mantiene mientras el control está activo (botón pulsado, interruptor en posición…)." } },
            { "h.Clignote tant qu'actif", new[] { "Clignote tant que la commande est active.", "Blinks while the control is active.", "Parpadea mientras el control está activo." } },
            { "h.Bascule", new[] { "Un appui allume la couleur, l'appui suivant l'éteint.", "One press turns the colour on, the next press turns it off.", "Una pulsación enciende el color, la siguiente lo apaga." } },

            { "ed.title", new[] { "Réaction : ", "Reaction: ", "Reacción: " } },
            { "ed.color", new[] { "Couleur", "Colour", "Color" } },
            { "ed.anim", new[] { "Animation", "Animation", "Animación" } },
            { "ed.test", new[] { "Tester", "Test", "Probar" } },
            { "ed.save", new[] { "Enregistrer", "Save", "Guardar" } },
            { "ed.delete", new[] { "Supprimer", "Delete", "Eliminar" } },
            { "ed.cancel", new[] { "Annuler", "Cancel", "Cancelar" } },
            { "ed.killNote", new[] { "Cet interrupteur envoie la même impulsion dans les deux sens : sa position est suivie en comptant les bascules. Si la flèche est inversée, corrige-la ici.", "This switch sends the same pulse both ways, so its position is tracked by counting flips. If the arrow is the wrong way round, fix it here.", "Este interruptor envía el mismo impulso en ambos sentidos: su posición se sigue contando los cambios. Si la flecha está invertida, corrígela aquí." } },
            { "ed.killFix", new[] { "Inverser la flèche", "Flip the arrow", "Invertir la flecha" } },

            { "p.FF0000", new[] { "Rouge", "Red", "Rojo" } }, { "p.FF6400", new[] { "Orange", "Orange", "Naranja" } },
            { "p.FFC800", new[] { "Jaune", "Yellow", "Amarillo" } }, { "p.00FF00", new[] { "Vert", "Green", "Verde" } },
            { "p.00FFFF", new[] { "Cyan", "Cyan", "Cian" } }, { "p.0000FF", new[] { "Bleu", "Blue", "Azul" } },
            { "p.8000FF", new[] { "Violet", "Purple", "Violeta" } }, { "p.FF0080", new[] { "Rose", "Pink", "Rosa" } },
            { "p.FFFFFF", new[] { "Blanc", "White", "Blanco" } }, { "p.000000", new[] { "Éteint", "Off", "Apagado" } },

            { "latch", new[] { " (bouton à accrochage)", " (latching button)", " (botón con enclavamiento)" } },
            { "KILL", new[] { "Interrupteur sous le capot rouge", "Switch under the red cover", "Interruptor bajo la tapa roja" } },
            { "ABS_PUSH", new[] { "Molette ABS : appui", "ABS knob: push", "Rueda ABS: pulsar" } },
            { "TC_PUSH", new[] { "Molette TC : appui", "TC knob: push", "Rueda TC: pulsar" } },
            { "ABS_LEFT", new[] { "Molette ABS : cran à gauche", "ABS knob: one step left", "Rueda ABS: un paso a la izquierda" } },
            { "ABS_RIGHT", new[] { "Molette ABS : cran à droite", "ABS knob: one step right", "Rueda ABS: un paso a la derecha" } },
            { "TC_LEFT", new[] { "Molette TC : cran à gauche", "TC knob: one step left", "Rueda TC: un paso a la izquierda" } },
            { "TC_RIGHT", new[] { "Molette TC : cran à droite", "TC knob: one step right", "Rueda TC: un paso a la derecha" } },
            { "JOY_UP", new[] { "Joystick : haut", "Joystick: up", "Joystick: arriba" } },
            { "JOY_DOWN", new[] { "Joystick : bas", "Joystick: down", "Joystick: abajo" } },
            { "JOY_LEFT", new[] { "Joystick : gauche", "Joystick: left", "Joystick: izquierda" } },
            { "JOY_RIGHT", new[] { "Joystick : droite", "Joystick: right", "Joystick: derecha" } },
            { "T_UP", new[] { "Interrupteur du bas n°{0} : haut", "Bottom switch #{0}: up", "Interruptor inferior n.º {0}: arriba" } },
            { "T_DOWN", new[] { "Interrupteur du bas n°{0} : bas", "Bottom switch #{0}: down", "Interruptor inferior n.º {0}: abajo" } },
            { "spring", new[] { " (à rappel)", " (spring-return)", " (con retorno)" } },
            { "num", new[] { "n°{0}", "#{0}", "n.º {0}" } },

            { "ov.header", new[] { "Overlay à l'écran", "On-screen overlay", "Overlay en pantalla" } },
            { "ov.on", new[] { "Afficher le CB1 à l'écran, avec mes étiquettes", "Show the CB1 on screen, with my labels", "Mostrar el CB1 en pantalla, con mis etiquetas" } },
            { "ov.note", new[] { "Mets le jeu en « plein écran fenêtré » (borderless) : rien ne peut s'afficher par-dessus un plein écran exclusif. Ne s'affiche pas dans un casque VR.", "Set the game to borderless (windowed fullscreen): nothing can show over exclusive fullscreen. Not shown in a VR headset.", "Pon el juego en «pantalla completa en ventana» (borderless): nada puede mostrarse sobre una pantalla completa exclusiva. No se muestra en un casco VR." } },
            { "ov.edit", new[] { "Modifier les étiquettes…", "Edit labels…", "Editar etiquetas…" } },
            { "ov.default", new[] { "Tous les jeux", "All games", "Todos los juegos" } },
            { "ov.profileNow", new[] { "Étiquettes utilisées : {0}", "Labels in use: {0}", "Etiquetas en uso: {0}" } },
            { "ov.gameNow", new[] { "Jeu SimHub : {0}", "SimHub game: {0}", "Juego de SimHub: {0}" } },
            { "ov.show", new[] { "Quand l'afficher", "When to show it", "Cuándo mostrarlo" } },
            { "ov.m.Always", new[] { "Toujours", "Always", "Siempre" } },
            { "ov.m.Press", new[] { "Quelques secondes après chaque appui", "A few seconds after each press", "Unos segundos tras cada pulsación" } },
            { "ov.m.Hold", new[] { "Tant que je maintiens une commande", "While I hold a control", "Mientras mantengo un control" } },
            { "ov.m.Toggle", new[] { "Une commande l'affiche / le cache", "A control shows / hides it", "Un control lo muestra / oculta" } },
            { "ov.key", new[] { "Commande : ", "Control: ", "Control: " } },
            { "ov.keyNote", new[] { "Choisis une commande que tu n'utilises pas en jeu : elle sert seulement à afficher l'overlay.", "Pick a control you don't use in the game: it only shows the overlay.", "Elige un control que no uses en el juego: solo sirve para mostrar el overlay." } },
            { "ov.secs", new[] { "Durée : {0} s", "Time: {0} s", "Duración: {0} s" } },
            { "ov.gameOnly", new[] { "Seulement quand un jeu est lancé", "Only while a game is running", "Solo con un juego en marcha" } },
            { "ov.onlyLabelled", new[] { "N'afficher que les commandes qui ont une étiquette", "Show only the controls that have a label", "Mostrar solo los controles con etiqueta" } },
            { "ov.car", new[] { "Allumer en vert ce qui est actif dans le jeu", "Light up in green what is active in the game", "Iluminar en verde lo que está activo en el juego" } },
            { "ov.carNote", new[] { "Reconnu d'après l'étiquette, ou le nom imprimé s'il n'y en a pas : phares, pleins phares, essuie-glaces, limiteur, DRS (clignote quand il est disponible), warnings, régulateur, frein à main, allumage. Selon ce que le jeu transmet à SimHub.", "Recognised from the label, or the printed name if there is none: lights, high beam, wipers, limiter, DRS (blinks when available), hazards, cruise control, handbrake, ignition. Depends on what the game sends to SimHub.", "Reconocido por la etiqueta, o el nombre impreso si no hay: luces, luces largas, limpiaparabrisas, limitador, DRS (parpadea cuando está disponible), warnings, control de crucero, freno de mano, encendido. Según lo que el juego transmite a SimHub." } },
            { "ov.size", new[] { "Taille", "Size", "Tamaño" } },
            { "ov.opacity", new[] { "Opacité du fond", "Background opacity", "Opacidad del fondo" } },
            { "ov.lock", new[] { "Verrouiller (les clics passent à travers)", "Lock (clicks go through)", "Bloquear (los clics lo atraviesan)" } },
            { "ov.reset", new[] { "Replacer en haut à gauche", "Move back to top left", "Volver arriba a la izquierda" } },
            { "ov.lockNote", new[] { "Non verrouillé : l'overlay s'affiche seulement tant que cette page est ouverte, pour le placer. Fais-le glisser avec la souris, molette pour la taille, puis verrouille-le : il suivra alors les réglages ci-dessus.", "Unlocked: the overlay only shows while this page is open, so you can place it. Drag it with the mouse, wheel for the size, then lock it: it then follows the settings above.", "Sin bloquear: el overlay solo se muestra mientras esta página está abierta, para colocarlo. Arrástralo con el ratón, rueda para el tamaño, y luego bloquéalo: entonces sigue los ajustes de arriba." } },
            { "ov.hint", new[] { "Glisse pour déplacer • molette pour la taille • verrouille-le dans la page du plugin", "Drag to move • wheel to resize • lock it on the plugin page", "Arrastra para mover • rueda para el tamaño • bloquéalo en la página del plugin" } },

            { "le.title", new[] { "Étiquettes de l'overlay", "Overlay labels", "Etiquetas del overlay" } },
            { "le.profile", new[] { "Profil : ", "Profile: ", "Perfil: " } },
            { "le.delete", new[] { "Supprimer ce profil", "Delete this profile", "Eliminar este perfil" } },
            { "le.help", new[] { "Écris ce que fait chaque commande dans le jeu (vide = le nom imprimé sur le boîtier). Astuce : appuie sur une commande du CB1, sa case est sélectionnée.", "Type what each control does in the game (empty = the name printed on the box). Tip: press a control on the CB1 to jump to its box.", "Escribe qué hace cada control en el juego (vacío = el nombre impreso en la caja). Truco: pulsa un control del CB1 y su casilla se selecciona." } },
            { "le.gameHelp", new[] { "« Tous les jeux » sert par défaut. Pour des étiquettes propres à {0}, choisis « {0} (nouveau) » dans la liste : il part d'une copie de « Tous les jeux » et sera utilisé automatiquement avec ce jeu.", "\"All games\" is the default. For labels only for {0}, pick \"{0} (new)\" in the list: it starts as a copy of \"All games\" and is used automatically with that game.", "«Todos los juegos» es el predeterminado. Para etiquetas propias de {0}, elige «{0} (nuevo)» en la lista: parte de una copia de «Todos los juegos» y se usa automáticamente con ese juego." } },
            { "le.gameOwn", new[] { "{0} a ses propres étiquettes, utilisées automatiquement avec ce jeu. « Tous les jeux » sert pour les autres.", "{0} has its own labels, used automatically with that game. \"All games\" is used for the others.", "{0} tiene sus propias etiquetas, usadas automáticamente con ese juego. «Todos los juegos» sirve para los demás." } },
            { "le.noGame", new[] { "« Tous les jeux » sert par défaut. Pour un profil propre à un jeu, lance ce jeu une fois avec SimHub puis reviens ici.", "\"All games\" is the default. For a profile for one game, start that game once with SimHub, then come back here.", "«Todos los juegos» es el predeterminado. Para un perfil propio de un juego, inicia ese juego una vez con SimHub y vuelve aquí." } },
            { "le.new", new[] { "{0} (nouveau)", "{0} (new)", "{0} (nuevo)" } },
            { "le.top", new[] { "Molettes et haut", "Knobs and top", "Ruedas y parte superior" } },
            { "le.buttons", new[] { "Boutons", "Buttons", "Botones" } },
            { "le.joy", new[] { "Joystick", "Joystick", "Joystick" } },
            { "le.bottom", new[] { "Interrupteurs du bas", "Bottom switches", "Interruptores inferiores" } },
            { "le.titles", new[] { "Titres des blocs", "Block titles", "Títulos de los bloques" } },
            { "le.G_ABS", new[] { "Bloc « ABS »", "\"ABS\" block", "Bloque «ABS»" } },
            { "le.G_TC", new[] { "Bloc « TC »", "\"TC\" block", "Bloque «TC»" } },
            { "le.G_T", new[] { "Bloc interrupteur n°{0}", "Switch #{0} block", "Bloque interruptor n.º {0}" } },
        };

        // Nom d'une commande dans la langue choisie.
        public static string Control(Cb1Control c)
        {
            if (c.Id.Length >= 5 && c.Id[0] == 'T' && char.IsDigit(c.Id[1]) && c.Id[2] == '_')
            {
                string n = c.Id.Substring(1, 1);
                return string.Format(T(c.Id.EndsWith("UP") ? "T_UP" : "T_DOWN"), n) + (Cb1Layout.IsSpring(c) ? T("spring") : "");
            }
            if (c.Kind == CtlKind.Latch) return c.Id + T("latch");
            if (S.ContainsKey(c.Id)) return T(c.Id);
            return c.Id == "ENGINE" ? "ENGINE START" : c.Id;
        }
    }
}
