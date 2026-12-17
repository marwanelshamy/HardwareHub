using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HardwareHub.Helpers
{
    // Reads a parts list the way people write it in Egypt (Arabic, English or both, Arabic digits,
    // shop words like "كباستور" or "ليد") and finds the matching part for each line.
    public static class PartsListMatcher
    {
        public record Part(int Id, string NameEn, string NameAr, string Sku, string Slug, string Category, decimal Price, int Stock, bool Featured);

        public record Candidate(Part Part, double Score);

        public class Line
        {
            public string Text { get; init; } = "";
            public int Requested { get; init; } = 1;      // what the person wrote
            public int PackSize { get; set; } = 1;          // e.g. "(10 pcs)" packs
            public int Quantity { get; set; } = 1;          // what goes in the box (packs)
            public List<Candidate> Candidates { get; init; } = new();
            public Candidate? Best => Candidates.FirstOrDefault();
            public bool Sure => Best != null && Best.Score >= SureScore;
        }

        public const double SureScore = 0.62;
        private const double MaybeScore = 0.34;

        // Egyptian shop vocabulary, franco and common misspellings -> the words used in part names
        private static readonly Dictionary<string, string> Words = new()
        {
            ["مقاومه"] = "resistor", ["مقاومات"] = "resistor", ["رزستور"] = "resistor", ["رزيستور"] = "resistor",
            ["مكثف"] = "capacitor", ["مكثفات"] = "capacitor", ["كباستور"] = "capacitor", ["كاباستور"] = "capacitor", ["كباسيتور"] = "capacitor", ["كاباسيتور"] = "capacitor", ["cap"] = "capacitor",
            ["ليد"] = "led", ["ليدات"] = "led", ["لمبه"] = "led", ["دايود"] = "diode", ["ثنائي"] = "diode", ["زينر"] = "zener",
            ["ترانزستور"] = "transistor", ["ترانزيستور"] = "transistor", ["موسفت"] = "mosfet",
            ["اردوينو"] = "arduino", ["اردينو"] = "arduino", ["اونو"] = "uno", ["نانو"] = "nano", ["ميجا"] = "mega", ["ميني"] = "mini", ["برو"] = "pro",
            ["راسبيري"] = "raspberry", ["رازبيري"] = "raspberry", ["باي"] = "pi",
            ["حساس"] = "sensor", ["سنسور"] = "sensor", ["حساسات"] = "sensor",
            ["حراره"] = "temperature", ["رطوبه"] = "humidity", ["ضغط"] = "pressure", ["غاز"] = "gas", ["حركه"] = "motion", ["مسافه"] = "distance",
            ["الترا"] = "ultrasonic", ["الترسونيك"] = "ultrasonic", ["التراسونيك"] = "ultrasonic", ["سونيك"] = "ultrasonic",
            ["موتور"] = "motor", ["ماتور"] = "motor", ["محرك"] = "motor", ["مواتير"] = "motor", ["سيرفو"] = "servo", ["سيرفوا"] = "servo", ["ستيبر"] = "stepper", ["درايفر"] = "driver",
            ["ريلاي"] = "relay", ["ريليه"] = "relay", ["ريلية"] = "relay",
            ["شاشه"] = "display", ["شاشات"] = "display", ["سفن"] = "7-segment", ["كيباد"] = "keypad",
            ["بطاريه"] = "battery", ["بطاريات"] = "battery", ["شاحن"] = "charger", ["منظم"] = "regulator",
            ["بريدبورد"] = "breadboard", ["بريد"] = "breadboard", ["بورده"] = "board", ["بورد"] = "board",
            ["سلك"] = "wire", ["اسلاك"] = "wire", ["جمبر"] = "jumper", ["جامبر"] = "jumper",
            ["زرار"] = "button", ["زر"] = "button", ["سويتش"] = "switch", ["مفتاح"] = "switch", ["بازر"] = "buzzer", ["بزر"] = "buzzer", ["سماعه"] = "speaker",
            ["بلوتوث"] = "bluetooth", ["واي"] = "wifi", ["فاي"] = "wifi", ["وايفاي"] = "wifi",
            ["احمر"] = "red", ["اخضر"] = "green", ["ازرق"] = "blue", ["اصفر"] = "yellow", ["ابيض"] = "white", ["برتقالي"] = "orange",
            ["متغيره"] = "potentiometer", ["بوتنشيوميتر"] = "potentiometer", ["بوتنشوميتر"] = "potentiometer", ["pot"] = "potentiometer",
            ["كاويه"] = "soldering", ["لحام"] = "solder", ["قصدير"] = "solder", ["ملتيميتر"] = "multimeter", ["افوميتر"] = "multimeter", ["آفوميتر"] = "multimeter",
            ["resistors"] = "resistor", ["capacitors"] = "capacitor", ["leds"] = "led", ["sensors"] = "sensor", ["motors"] = "motor", ["relays"] = "relay", ["wires"] = "wire", ["buttons"] = "button",
            ["ultrasound"] = "ultrasonic", ["pot."] = "potentiometer", ["avometer"] = "multimeter",
            ["قناتين"] = "2-channel", ["قناه"] = "channel", ["قنوات"] = "channel", ["ch"] = "channel", ["channels"] = "channel",
            ["male"] = "m", ["female"] = "f", ["ذكر"] = "m", ["انثي"] = "f", ["نتايه"] = "f", ["دكر"] = "m",
            ["مخرم"] = "stripboard", ["بيرفورد"] = "perfboard", ["فلكس"] = "flux", ["شاشه lcd"] = "lcd"
        };

        // Words that say nothing about which part it is
        private static readonly HashSet<string> Noise = new()
        {
            "x", "pcs", "pc", "piece", "pieces", "قطعه", "قطع", "حبه", "حبات", "عدد", "و", "of", "the", "a", "an", "and", "with", "for",
            "1/4w", "ربع", "وات", "module", "موديول", "مديول", "موديل", "ال"
        };

        public static string Normalize(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s.Normalize(NormalizationForm.FormKC))
            {
                var c = ch switch
                {
                    >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                    >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                    'أ' or 'إ' or 'آ' => 'ا',
                    'ة' => 'ه',
                    'ى' => 'ي',
                    'ـ' => '\0',
                    'Ω' or 'Ω' => '\0',
                    'µ' or 'μ' => 'u',
                    '×' or '*' => 'x',
                    '،' or ',' or ';' or '(' or ')' or '[' or ']' or '+' or '&' or '|' => ' ',
                    _ => char.ToLowerInvariant(ch)
                };
                if (c == '\0') continue;
                // drop Arabic short vowels
                if (c >= 'ً' && c <= 'ْ') continue;
                sb.Append(c);
            }
            var t = sb.ToString();
            t = Regex.Replace(t, @"\bال(?=\p{IsArabic}{3,})", "");                 // الحساس -> حساس
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:كيلو|kohm|k ohm|kΩ|k)\b", "$1k");
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:ميجا اوم|mohm|meg)\b", "$1m");
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:اوم|ohms?|r)\b", "$1");
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:ميكرو فاراد|ميكرو|uf)\b", "$1uf");
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:نانو فاراد|nf)\b", "$1nf");
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:بيكو فاراد|بيكو|pf)\b", "$1pf");
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:مم|mm)\b", "$1mm");
            t = Regex.Replace(t, @"(\d+(?:\.\d+)?)\s*(?:فولت|v)\b", "$1v");
            t = Regex.Replace(t, @"(\d+)\s*-\s*(\d+)", "$1-$2");
            // jumper wire ends, as shops say them: "male male", "ذكر انثى" -> m-m, m-f
            const string M = "(?:male|ذكر|دكر|m)", F = "(?:female|انثي|نتايه|f)";
            t = Regex.Replace(t, $@"(?<![\w-]){M}\s*[-/ ]\s*{M}(?![\w-])", "m-m");
            t = Regex.Replace(t, $@"(?<![\w-]){M}\s*[-/ ]\s*{F}(?![\w-])", "m-f");
            t = Regex.Replace(t, $@"(?<![\w-]){F}\s*[-/ ]\s*{M}(?![\w-])", "m-f");
            t = Regex.Replace(t, $@"(?<![\w-]){F}\s*[-/ ]\s*{F}(?![\w-])", "f-f");
            return Regex.Replace(t, @"\s+", " ").Trim();
        }

        public static List<string> Tokens(string normalized)
        {
            var list = new List<string>();
            foreach (var raw in normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var w = raw.Trim('-', '.', ':', '/', '"', '\'');
                if (w.Length == 0 || Noise.Contains(w)) continue;
                if (Words.TryGetValue(w, out var mapped)) w = mapped;
                else if (w.StartsWith("ال") && w.Length > 4 && Words.TryGetValue(w[2..], out mapped)) w = mapped;
                list.Add(w);
                // "hc-sr04" also matches "hcsr04" and "sr04"
                if (w.Contains('-')) { list.Add(w.Replace("-", "")); list.AddRange(w.Split('-', StringSplitOptions.RemoveEmptyEntries).Where(p => p.Length > 1 || char.IsDigit(p[0]))); }
            }
            return list;
        }

        private static readonly Regex Numbering = new(@"^\s*(?:[-•*·▪●]+|\d{1,2}[.)])\s+", RegexOptions.Compiled);
        private static readonly Regex QtyFront = new(@"^(\d{1,4})\s*(?:x|pcs|pc|قطعه|قطع|حبه|حبات)?\s+(.+)$", RegexOptions.Compiled);
        private static readonly Regex QtyBack = new(@"^(.+?)\s*(?:x\s*(\d{1,4})|(\d{1,4})\s*(?:x|pcs|pc|قطعه|قطع|حبه|حبات))$", RegexOptions.Compiled);
        private static readonly Regex QtyWord = new(@"^(.+?)\s+(?:عدد|qty)\s*:?\s*(\d{1,4})$", RegexOptions.Compiled);
        private static readonly Regex Pack = new(@"\((\d+)\s*pcs\)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static (int Qty, string Text) SplitQuantity(string line)
        {
            var t = Normalize(Numbering.Replace(line, ""));
            Match m;
            if ((m = QtyWord.Match(t)).Success) return (int.Parse(m.Groups[2].Value), m.Groups[1].Value);
            if ((m = QtyBack.Match(t)).Success) return (int.Parse(m.Groups[2].Success && m.Groups[2].Value != "" ? m.Groups[2].Value : m.Groups[3].Value), m.Groups[1].Value);
            if ((m = QtyFront.Match(t)).Success)
            {
                // "10k resistor" starts with a value, not a quantity: QtyFront needs a space after the digits.
                // "4 channel relay" / "4 قنوات" is the part's name, not four of them.
                if (Regex.IsMatch(m.Groups[2].Value, @"^(?:channel|channels|ch|قناه|قنوات|digit|digits|way|bit)\b")) return (1, t);
                return (int.Parse(m.Groups[1].Value), m.Groups[2].Value);
            }
            return (1, t);
        }

        private class Indexed
        {
            public Part Part = null!;
            public HashSet<string> Tokens = new();
            public HashSet<string> NameTokens = new();
            public int PackSize = 1;
        }

        public static List<Line> Match(string text, IReadOnlyList<Part> parts, int maxLines = 60)
        {
            var index = parts.Select(p =>
            {
                var nameTokens = Tokens(Normalize($"{p.NameEn} {p.NameAr} {p.Sku.Replace("HH-", "")}")).ToHashSet();
                var tokens = Tokens(Normalize(p.Category.Replace('-', ' '))).Concat(nameTokens).ToHashSet();
                // singular category words help "sensor"/"resistor" style lines
                foreach (var w in p.Category.Split('-')) if (w.EndsWith('s')) tokens.Add(w.TrimEnd('s'));
                var pack = Pack.Match(p.NameEn);
                return new Indexed { Part = p, Tokens = tokens, NameTokens = nameTokens, PackSize = pack.Success ? int.Parse(pack.Groups[1].Value) : 1 };
            }).ToList();

            var result = new List<Line>();
            foreach (var raw in text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 1).Take(maxLines))
            {
                var (qty, rest) = SplitQuantity(raw);
                qty = Math.Clamp(qty, 1, 999);
                var query = Tokens(rest).Distinct().ToList();
                // capacitor codes as printed on the part: 104 = 100nF, 105 = 1uF, 221 = 220pF
                if (query.Contains("capacitor") || query.Contains("ceramic"))
                    query = query.Select(CapCode).Distinct().ToList();
                if (query.Count == 0) continue;

                // model codes and values ("esp32", "10k", "100nf") count more than plain words
                double Weight(string w) => w.Any(char.IsDigit) ? 3 : w.Length <= 2 ? 0.5 : 1;
                var total = query.Sum(Weight);

                var scored = index.Select(ix =>
                {
                    double hit = 0;
                    var valueMissed = false;
                    foreach (var q in query)
                    {
                        if (ix.NameTokens.Contains(q)) hit += Weight(q);
                        else if (ix.Tokens.Contains(q)) hit += Weight(q) * 0.85;   // only the family matches
                        else if (q.Length >= 4 && !q.Any(char.IsDigit) && ix.Tokens.Any(t => t.StartsWith(q) || (t.Length >= 4 && q.StartsWith(t)))) hit += Weight(q) * 0.7;
                        else if (q.Any(char.IsDigit)) valueMissed = true;
                    }
                    var score = hit / total;
                    if (valueMissed) score *= 0.55;                        // wrong value is a different part
                    score -= 0.01 * Math.Max(0, ix.Tokens.Count - query.Count); // prefer the plainest match
                    if (ix.Part.Stock <= 0) score -= 0.05;
                    if (ix.Part.Featured) score += 0.02;
                    return (ix, score);
                })
                .Where(x => x.score >= MaybeScore)
                .OrderByDescending(x => x.score)
                .Take(4)
                .ToList();

                var line = new Line
                {
                    Text = raw,
                    Requested = qty,
                    Candidates = scored.Select(x => new Candidate(x.ix.Part, Math.Round(x.score, 3))).ToList()
                };
                if (scored.Count > 0) SetPack(line, scored[0].ix.PackSize);
                result.Add(line);
            }
            return result;
        }

        private static string CapCode(string w)
        {
            if (w.Length != 3 || !w.All(char.IsDigit) || w[2] > '6') return w;
            var pf = int.Parse(w[..2]) * Math.Pow(10, w[2] - '0');
            string Fmt(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
            return pf >= 1_000_000 ? Fmt(pf / 1_000_000) + "uf" : pf >= 1000 ? Fmt(pf / 1000) + "nf" : Fmt(pf) + "pf";
        }

        // 50 resistors from a 10-piece pack = 5 packs; 3 from a 10-piece pack = 1 pack
        public static void SetPack(Line line, int packSize)
        {
            line.PackSize = Math.Max(1, packSize);
            line.Quantity = line.PackSize > 1 && line.Requested >= line.PackSize
                ? (int)Math.Ceiling(line.Requested / (double)line.PackSize)
                : line.PackSize > 1 ? 1 : line.Requested;
        }

        public static int PackSizeOf(string nameEn)
        {
            var m = Pack.Match(nameEn);
            return m.Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 1;
        }
    }
}
