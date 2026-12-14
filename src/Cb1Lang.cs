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
        static int lang = 0;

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
            { "rules", new[] { "Réactions :", "Reactions:", "Reacciones:" } },
            { "noRules", new[] { "Aucune réaction pour l'instant.", "No reactions yet.", "Ninguna reacción por ahora." } },
            { "baseColor", new[] { "Couleur de base", "Base colour", "Color base" } },
            { "pick", new[] { "Choisir une couleur…", "Choose a colour…", "Elegir un color…" } },
            { "pickShort", new[] { "Choisir…", "Choose…", "Elegir…" } },
            { "brightness", new[] { "Luminosité", "Brightness", "Brillo" } },
            { "effect", new[] { "Effet", "Effect", "Efecto" } },
            { "speed", new[] { "Vitesse de l'effet", "Effect speed", "Velocidad del efecto" } },
            { "shown", new[] { "couleur affichée en ce moment sur le CB1", "colour currently shown on the CB1", "color mostrado ahora en el CB1" } },
            { "game", new[] { "Couleurs selon le jeu", "Game colours", "Colores según el juego" } },
            { "gameOn", new[] { "Activer (avec tous les jeux reconnus par SimHub)", "Enable (works with every game SimHub supports)", "Activar (con todos los juegos compatibles con SimHub)" } },
            { "gameHelp", new[] { "Clique sur une pastille pour changer sa couleur, sur ▶ pour l'essayer sur le CB1.", "Click a swatch to change its colour, ▶ to try it on the CB1.", "Haz clic en una muestra para cambiar su color, en ▶ para probarlo en el CB1." } },
            { "demo", new[] { "Démo complète (17 s, sans jeu)", "Full demo (17 s, no game needed)", "Demo completa (17 s, sin juego)" } },
            { "try", new[] { "Essayer sur le CB1", "Try it on the CB1", "Probar en el CB1" } },
            { "demoRunning", new[] { "Démo en cours…", "Demo running…", "Demo en curso…" } },
            { "waitSimhub", new[] { "En attente des données de SimHub.", "Waiting for SimHub data.", "Esperando datos de SimHub." } },
            { "gameDetected", new[] { "Jeu détecté : ", "Game detected: ", "Juego detectado: " } },
            { "noGame", new[] { "Aucun jeu en cours.", "No game running.", "Ningún juego en curso." } },
            { "noGameLast", new[] { "Aucun jeu en cours (dernier jeu : {0}).", "No game running (last game: {0}).", "Ningún juego en curso (último juego: {0})." } },
            { "layers", new[] { "Les couleurs du jeu passent par-dessus l'effet de base, et les réactions aux boutons par-dessus les couleurs du jeu. Les démos lancées ici passent devant tout.", "Game colours override the base effect, and button reactions override game colours. Demos started here show on top of everything.", "Los colores del juego se superponen al efecto base y las reacciones a los botones, a los colores del juego. Las demos lanzadas aquí se muestran por encima de todo." } },
            { "disclaimer", new[] { "Projet indépendant, non affilié à PXN.", "Independent project, not affiliated with PXN.", "Proyecto independiente, sin afiliación con PXN." } },

            { "GStart", new[] { "Feux de départ", "Start lights", "Semáforo de salida" } },
            { "GPit", new[] { "Limiteur des stands", "Pit limiter", "Limitador de boxes" } },
            { "GFlags", new[] { "Drapeaux", "Flags", "Banderas" } },
            { "GBlink", new[] { "Clignotants et warnings", "Turn signals and hazards", "Intermitentes y warnings" } },
            { "GAbsTc", new[] { "ABS / antipatinage", "ABS / traction control", "ABS / control de tracción" } },
            { "GFuel", new[] { "Alerte carburant", "Low fuel warning", "Alerta de combustible" } },
            { "GPark", new[] { "Frein de parc (ETS2 / ATS)", "Parking brake (ETS2 / ATS)", "Freno de mano (ETS2 / ATS)" } },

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
        };

        // Nom d'une commande dans la langue choisie.
        public static string Control(Cb1Control c)
        {
            if (c.Id.Length >= 5 && c.Id[0] == 'T' && char.IsDigit(c.Id[1]) && c.Id[2] == '_')
            {
                string n = c.Id.Substring(1, 1);
                return string.Format(T(c.Id.EndsWith("UP") ? "T_UP" : "T_DOWN"), n) + (n == "1" ? T("spring") : "");
            }
            if (c.Kind == CtlKind.Latch) return c.Id + T("latch");
            if (S.ContainsKey(c.Id)) return T(c.Id);
            return c.Id == "ENGINE" ? "ENGINE START" : c.Id;
        }
    }
}
