// What a control does in the game, guessed from its label ("Phares", "Wipers", "DRS"...), so that the overlay can
// light it up while that function is really active in the car. A label that matches nothing is simply never lit.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PxnCb1
{
    public static class Cb1CarState
    {
        public const int Off = 0, Active = 1, Available = 2;   // Available: can be used now (DRS), shown blinking

        class Entry
        {
            public Regex Words;
            public Func<GameSnap, int> State;
            public Entry(string words, Func<GameSnap, int> state) { Words = new Regex(words, RegexOptions.CultureInvariant); State = state; }
        }

        static int On(double v) { return v >= 1 ? Active : Off; }

        // First match wins, so the precise functions come before the general ones ("headlight flash" before "light").
        // The words are compared in lower case and without accents, in French, English and Spanish.
        static readonly List<Entry> Entries = new List<Entry>
        {
            new Entry(@"\bdrs\b", g => g.DrsOn >= 1 ? Active : g.DrsReady >= 1 ? Available : Off),
            new Entry(@"limiter|limiteur|limitador|\bpit limit", g => On(g.PitLim)),
            new Entry(@"\bwarnings?\b|hazard|detresse|emergencia", g => On(g.Hazard)),
            new Entry(@"\bflash|appels? (de )?phare|rafaga", g => On(g.LightFlash)),
            new Entry(@"pleins? phares?|feux de route|\b(high|hi|full|main) ?beam|luces largas|luz larga", g => On(g.HighBeam)),
            new Entry(@"(rain|pluie|lluvia).*(light|feux?\b|luz|luces)|(light|feux?\b|luz|luces).*(rain|pluie|lluvia)", g => On(g.RainLight)),
            // Other lights than the headlights: SimHub says nothing about them, so never lit
            new Entry(@"(?=.*(light|\bfeux?\b|\bphares?\b|\bluz\b|\bluces\b|\bfaros?\b)).*(\b(pit|start|shift|dash|dashboard|cabin|interior|brake|stop|tail|rear|reverse|side|parking|position|fog|cockpit|map|roof|recul|arriere|interieur|interieure|freno|posicion|trasera|traseras|interior|interiores)\b|brouillard|niebla)", null),
            new Entry(@"\bphares?\b|\bfeux?\b|\b(head)?lights?\b|\blow ?beam|\beclairage\b|\bfaros?\b|\bluces\b|\bluz\b", g => On(g.Lights)),
            new Entry(@"\bessui|wiper|\blimpia", g => On(g.Wipers)),
            new Entry(@"cruise|regulateur|crucero", g => On(g.Cruise)),
            new Entry(@"hand ?brake|\bpark(ing)? brake|\be ?brake|frein a main|frein de (parc|parking|stationnement)|freno (de )?(mano|estacionamiento)", g => On(g.Park)),
            new Entry(@"\ballumage\b|\bcontact\b|ignition|\bencendido\b|\bcontacto\b", g => On(g.Ignition)),
        };

        // The state to show for a label, or null when the label names no known function.
        public static Func<GameSnap, int> For(string label)
        {
            string s = Plain(label);
            if (s.Length == 0) return null;
            foreach (Entry e in Entries) if (e.Words.IsMatch(s)) return e.State;
            return null;
        }

        // Lower case, without accents, "-" and "_" as spaces.
        static string Plain(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            StringBuilder b = new StringBuilder(s.Length);
            foreach (char c in s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(c == '-' || c == '_' ? ' ' : c);
            return b.ToString();
        }
    }
}
