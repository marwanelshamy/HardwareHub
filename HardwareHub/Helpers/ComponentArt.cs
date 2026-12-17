using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using HardwareHub.Models;
using Microsoft.AspNetCore.Html;

namespace HardwareHub.Helpers
{
    // Draws every part as a small technical illustration, generated from its category and specs.
    // Elements with class "on" only light up when the part is "powered" (card hover / detail page),
    // see .part.is-on rules in site.css.
    public static class ComponentArt
    {
        private const int W = 240, H = 180;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static IHtmlContent Render(Product p, string? cssClass = null)
        {
            var specs = p.Specs();
            string S(string k) => specs.TryGetValue(k, out var v) ? v : string.Empty;
            var glyph = p.Category?.Glyph ?? "module";
            var seed = (int)(Hash(p.Sku) % 1000);
            var sb = new StringBuilder();

            switch (glyph)
            {
                case "board": Board(sb, p, S("_label"), Int(S("_pins"), 30), seed); break;
                case "ic":
                    if (S("Package").StartsWith("DIP")) Dip(sb, S("_label"), Int(S("_pins"), 8));
                    else Module(sb, S("_label"), "#1D4E89", seed);
                    break;
                case "sensor": Sensor(sb, S("_label"), seed); break;
                case "display": Display(sb, S("_screen"), seed); break;
                case "motor": Motor(sb, S("_shape")); break;
                case "servo": Servo(sb); break;
                case "wireless": Wireless(sb, S("_label")); break;
                case "power": Module(sb, S("_label"), "#2B2F36", seed, power: true); break;
                case "battery": Battery(sb, S("_bat"), S("Voltage"), S("Capacity")); break;
                case "resistor": Resistor(sb, S("Resistance"), S("_res")); break;
                case "capacitor": Capacitor(sb, S("_cap"), S("Capacitance"), S("Voltage"), S("Inductance")); break;
                case "pot": Pot(sb, S("_pot")); break;
                case "transistor": Transistor(sb, S("_label"), S("_pkg")); break;
                case "diode": Diode(sb, S("_label")); break;
                case "led":
                case "ledstrip": Led(sb, S("_color"), S("Size")); break;
                case "breadboard": Breadboard(sb, S("_bb")); break;
                case "cable": Cable(sb, S("_wire")); break;
                case "header": Header(sb, S("_hdr")); break;
                case "switch": Switch(sb, S("_sw")); break;
                case "relay": Relay(sb, S("_relay")); break;
                default: Tool(sb, S("_tool")); break;
            }

            var label = WebUtility.HtmlEncode(p.NameEn);
            var svg = $"<svg class=\"part-art {cssClass}\" viewBox=\"0 0 {W} {H}\" role=\"img\" aria-label=\"{label}\" xmlns=\"http://www.w3.org/2000/svg\">{sb}</svg>";
            return new HtmlString(svg);
        }

        // ---------------- families ----------------

        private static void Board(StringBuilder sb, Product p, string label, int pins, int seed)
        {
            var brand = p.Brand?.Name ?? "";
            var color = brand switch
            {
                "Arduino" => "#00838A",
                "Espressif" => "#20252B",
                "Raspberry Pi" => "#1F6B4E",
                "STMicroelectronics" => "#1D3E8A",
                "Seeed Studio" => "#2A2A2E",
                "Adafruit" => "#22262B",
                "Wemos" => "#1F3F7A",
                _ => "#1F5F4A"
            };
            var perSide = Math.Clamp(pins / 2, 4, 20);
            var bw = Math.Clamp(60 + perSide * 7, 120, 200);
            var bh = pins >= 40 ? 104 : 88;
            int x = (W - bw) / 2, y = (H - bh) / 2;

            sb.Append(Rect(x, y, bw, bh, color, rx: 6, extra: "class=\"pcb\""));
            // mounting holes
            foreach (var (hx, hy) in new[] { (x + 8, y + 8), (x + bw - 8, y + 8), (x + 8, y + bh - 8), (x + bw - 8, y + bh - 8) })
                sb.Append(Circle(hx, hy, 3.5, "#D9A441")).Append(Circle(hx, hy, 1.8, "#EEF0E8"));
            // header rows
            var pitch = (bw - 34) / (double)(perSide - 1);
            for (var i = 0; i < perSide; i++)
            {
                var px = x + 17 + i * pitch;
                sb.Append(Rect(px - 2.6, y + 4, 5.2, 5.2, "#14161A")).Append(Rect(px - 1.2, y + 5.4, 2.4, 2.4, "#D9A441"));
                sb.Append(Rect(px - 2.6, y + bh - 9.2, 5.2, 5.2, "#14161A")).Append(Rect(px - 1.2, y + bh - 7.8, 2.4, 2.4, "#D9A441"));
            }
            // copper traces that run when powered
            sb.Append($"<path class=\"trace on\" d=\"M{x + 20} {y + 22} H{x + bw / 2 - 18} V{y + bh / 2}\" />");
            sb.Append($"<path class=\"trace on\" d=\"M{x + bw - 20} {y + bh - 22} H{x + bw / 2 + 18} V{y + bh / 2}\" />");
            // USB port on the start edge
            sb.Append(Rect(x - 6, y + bh / 2 - 9, 18, 18, "#B9C0C8", rx: 2)).Append(Rect(x - 6, y + bh / 2 - 5, 6, 10, "#7D8691"));
            // main chip
            int cw = 38, cx = x + bw / 2 - 19, cy = y + bh / 2 - 19;
            for (var i = 0; i < 6; i++)
            {
                var o = 6 + i * 5.2;
                sb.Append(Rect(cx + o, cy - 3, 2, 3, "#C9CED6")).Append(Rect(cx + o, cy + cw, 2, 3, "#C9CED6"));
                sb.Append(Rect(cx - 3, cy + o, 3, 2, "#C9CED6")).Append(Rect(cx + cw, cy + o, 3, 2, "#C9CED6"));
            }
            sb.Append(Rect(cx, cy, cw, cw, "#16181C", rx: 2)).Append(Circle(cx + 6, cy + 6, 1.6, "#3A3F47"));
            sb.Append(Text(cx + cw / 2, cy + cw / 2 + 3.5, Short(label, 6), 8.5, "#E9ECEF", bold: true));
            // power LED + crystal
            sb.Append(Rect(x + bw - 30, y + 20, 7, 4, "#5A1C1C")).Append(Rect(x + bw - 30, y + 20, 7, 4, "#FF4D4F", extra: "class=\"on glow\""));
            sb.Append(Rect(x + bw - 30, y + 30, 7, 4, "#1C3A5A")).Append(Rect(x + bw - 30, y + 30, 7, 4, "#4DA3FF", extra: "class=\"on blink\""));
            sb.Append(Rect(x + 26, y + bh - 30, 14, 6, "#C9CED6", rx: 3));
            sb.Append(Text(x + bw - 14, y + bh - 14, label.Length > 0 ? "" : "", 6, "#fff"));
        }

        private static void Dip(StringBuilder sb, string label, int pins)
        {
            var perSide = Math.Clamp(pins / 2, 2, 20);
            var bw = Math.Max(60, perSide * 9 + 14);
            int bh = 54, x = (W - bw) / 2, y = (H - bh) / 2;
            for (var i = 0; i < perSide; i++)
            {
                var px = x + 9 + i * 9;
                sb.Append(Rect(px, y - 12, 4, 13, "#C9CED6")).Append(Rect(px, y + bh - 1, 4, 13, "#C9CED6"));
                sb.Append(Rect(px + 0.8, y - 12, 2.4, 4, "#D9A441", extra: "class=\"on\""));
                sb.Append(Rect(px + 0.8, y + bh + 8, 2.4, 4, "#D9A441", extra: "class=\"on\""));
            }
            sb.Append(Rect(x, y, bw, bh, "#1A1C20", rx: 3));
            sb.Append($"<path d=\"M{x} {y + bh / 2 - 7} a7 7 0 0 1 0 14\" fill=\"#0E0F12\" />");
            sb.Append(Circle(x + 9, y + bh - 9, 2.5, "#2C3037"));
            sb.Append(Text(x + bw / 2, y + bh / 2 + 4, Short(label, 8), 12, "#E9ECEF", bold: true));
        }

        private static void Module(StringBuilder sb, string label, string pcb, int seed, bool power = false)
        {
            int x = 40, y = 38, bw = 160, bh = 104;
            sb.Append(Rect(x, y, bw, bh, pcb, rx: 5));
            for (var i = 0; i < 6; i++)
                sb.Append(Rect(x + 12, y + 14 + i * 14, 6, 6, "#14161A")).Append(Rect(x + 13.5, y + 15.5 + i * 14, 3, 3, "#D9A441"));
            if (power)
            {
                // toroid inductor + electrolytic caps + screw terminals
                sb.Append(Circle(x + 70, y + 52, 24, "#3B3B3B")).Append(Circle(x + 70, y + 52, 13, pcb));
                sb.Append($"<circle cx=\"{x + 70}\" cy=\"{y + 52}\" r=\"18.5\" fill=\"none\" stroke=\"#C8793A\" stroke-width=\"6\" stroke-dasharray=\"2 2.2\" />");
                sb.Append(Circle(x + 122, y + 30, 12, "#1E3A8A")).Append(Circle(x + 122, y + 30, 9, "#2E4FA8"));
                sb.Append(Circle(x + 122, y + 74, 12, "#1E3A8A")).Append(Circle(x + 122, y + 74, 9, "#2E4FA8"));
                sb.Append(Rect(x + 140, y + 44, 14, 16, "#2563EB", rx: 2)).Append(Circle(x + 147, y + 52, 4, "#C9CED6"));
                sb.Append(Rect(x + 30, y + 86, 22, 10, "#16181C", rx: 1)).Append(Text(x + 41, y + 93.5, Short(label, 5), 6, "#C9CED6"));
                sb.Append(Rect(x + 140, y + 88, 6, 4, "#5A1C1C")).Append(Rect(x + 140, y + 88, 6, 4, "#FF4D4F", extra: "class=\"on glow\""));
            }
            else
            {
                sb.Append(Rect(x + 60, y + 30, 46, 46, "#16181C", rx: 2));
                for (var i = 0; i < 7; i++)
                {
                    sb.Append(Rect(x + 64 + i * 6, y + 26, 2, 4, "#C9CED6")).Append(Rect(x + 64 + i * 6, y + 76, 2, 4, "#C9CED6"));
                }
                sb.Append(Text(x + 83, y + 57, Short(label, 6), 9, "#E9ECEF", bold: true));
                sb.Append(Rect(x + 122, y + 20, 22, 64, "#16181C", rx: 2));
                for (var i = 0; i < 4; i++) sb.Append(Circle(x + 133, y + 30 + i * 15, 4.5, "#C9CED6"));
                sb.Append(Rect(x + 32, y + 86, 6, 4, "#1C3A5A")).Append(Rect(x + 32, y + 86, 6, 4, "#4DA3FF", extra: "class=\"on blink\""));
            }
        }

        private static void Sensor(StringBuilder sb, string label, int seed)
        {
            int x = 52, y = 30, bw = 136, bh = 110;
            var u = label.ToUpperInvariant();
            sb.Append(Rect(x, y, bw, bh, u.StartsWith("MQ") ? "#1F5F4A" : "#1D4E89", rx: 6));
            // header at bottom
            for (var i = 0; i < 4; i++)
            {
                var px = x + 38 + i * 18;
                sb.Append(Rect(px, y + bh - 2, 5, 16, "#C9CED6"));
                sb.Append(Rect(px - 2, y + bh - 12, 9, 9, "#14161A"));
            }
            sb.Append(Circle(x + 10, y + 10, 4, "#D9A441")).Append(Circle(x + bw - 10, y + 10, 4, "#D9A441"));

            if (u.Contains("SR04"))
            {
                foreach (var cx in new[] { x + 36, x + bw - 36 })
                {
                    sb.Append(Circle(cx, y + 46, 26, "#C9CED6")).Append(Circle(cx, y + 46, 20, "#2B2F36"));
                    sb.Append($"<circle cx=\"{cx}\" cy=\"{y + 46}\" r=\"15\" fill=\"none\" stroke=\"#4B525C\" stroke-width=\"1.5\" stroke-dasharray=\"2 2\"/>");
                }
                sb.Append($"<path class=\"wave on\" d=\"M{x + 62} {y + 46} q6 -10 12 0 t12 0\" />");
            }
            else if (u == "PIR")
            {
                sb.Append($"<path d=\"M{x + 30} {y + 72} a38 38 0 0 1 76 0 z\" fill=\"#F4F5F0\" />");
                for (var i = 0; i < 4; i++)
                    sb.Append($"<path d=\"M{x + 38 + i * 15} {y + 72} q7 -30 14 0\" fill=\"none\" stroke=\"#D9DCD2\" stroke-width=\"1.5\"/>");
                sb.Append($"<path class=\"wave on\" d=\"M{x + 46} {y + 26} q22 -14 44 0\" />");
            }
            else if (u.StartsWith("DHT"))
            {
                var c = u == "DHT11" ? "#3B82F6" : "#F4F5F0";
                sb.Append(Rect(x + 40, y + 12, 56, 70, c, rx: 4));
                for (var r = 0; r < 5; r++)
                    for (var k = 0; k < 4; k++)
                        sb.Append(Rect(x + 47 + k * 12, y + 20 + r * 12, 7, 6, u == "DHT11" ? "#1E40AF" : "#B9BDB2", rx: 1));
            }
            else if (u.StartsWith("MQ") || u is "CO2" or "PM2.5")
            {
                sb.Append(Circle(x + bw / 2, y + 48, 32, "#B9C0C8")).Append(Circle(x + bw / 2, y + 48, 26, "#8B939D"));
                for (var r = -3; r <= 3; r++)
                    sb.Append($"<line x1=\"{x + bw / 2 - 24}\" y1=\"{y + 48 + r * 6}\" x2=\"{x + bw / 2 + 24}\" y2=\"{y + 48 + r * 6}\" stroke=\"#6B737D\" stroke-width=\"1\"/>");
                sb.Append(Circle(x + bw / 2, y + 48, 26, "#FF7A1A", extra: "class=\"on glow\" opacity=\".35\""));
            }
            else if (u is "SOIL" or "RAIN" or "WATER")
            {
                sb.Append($"<path d=\"M{x + 30} {y + 8} h76 v60 l-14 26 h-48 l-14 -26 z\" fill=\"#1E2A3A\" />");
                for (var i = 0; i < 5; i++)
                    sb.Append(Rect(x + 40 + i * 12, y + 14, 4, 70, "#D9A441", rx: 2));
                sb.Append($"<path class=\"wave on\" d=\"M{x + 26} {y + 90} q10 -8 20 0 t20 0 t20 0 t20 0\" />");
            }
            else
            {
                sb.Append(Rect(x + 46, y + 22, 44, 44, "#16181C", rx: 3));
                for (var i = 0; i < 5; i++)
                {
                    sb.Append(Rect(x + 50 + i * 8, y + 18, 2.5, 4, "#C9CED6")).Append(Rect(x + 50 + i * 8, y + 66, 2.5, 4, "#C9CED6"));
                }
                sb.Append(Text(x + 68, y + 48, Short(label, 6), 9, "#E9ECEF", bold: true));
                sb.Append(Circle(x + 68, y + 44, 30, "#4DA3FF", extra: "class=\"on ring\" fill-opacity=\"0\" stroke=\"#4DA3FF\" stroke-width=\"1.5\""));
            }
            sb.Append(Rect(x + bw - 24, y + bh - 30, 7, 4, "#5A1C1C")).Append(Rect(x + bw - 24, y + bh - 30, 7, 4, "#FF4D4F", extra: "class=\"on glow\""));
        }

        private static void Display(StringBuilder sb, string screen, int seed)
        {
            switch (screen)
            {
                case "round":
                    sb.Append(Circle(120, 90, 66, "#16181C")).Append(Circle(120, 90, 56, "#0B0D10"));
                    sb.Append("<g class=\"on\">");
                    sb.Append("<circle cx=\"120\" cy=\"90\" r=\"56\" fill=\"#0E1A2E\"/>");
                    sb.Append("<circle cx=\"120\" cy=\"90\" r=\"44\" fill=\"none\" stroke=\"#D9A441\" stroke-width=\"6\" stroke-dasharray=\"200 300\" stroke-linecap=\"round\" transform=\"rotate(-90 120 90)\"/>");
                    sb.Append(Text(120, 98, "72%", 22, "#F4F5F0", bold: true));
                    sb.Append("</g>");
                    return;
                case "seg":
                    sb.Append(Rect(30, 50, 180, 80, "#1A1C20", rx: 4));
                    for (var d = 0; d < 4; d++) Seg(sb, 46 + d * 40, 62, d == 1);
                    return;
                case "matrix":
                    sb.Append(Rect(52, 22, 136, 136, "#1D4E89", rx: 4)).Append(Rect(58, 28, 124, 124, "#16181C", rx: 2));
                    var heart = new[] { "01100110", "11111111", "11111111", "11111111", "01111110", "00111100", "00011000", "00000000" };
                    for (var r = 0; r < 8; r++)
                        for (var c = 0; c < 8; c++)
                        {
                            var cx = 66 + c * 15.4; var cy = 36 + r * 15.4;
                            sb.Append(Circle(cx, cy, 5.2, "#3A1214"));
                            if (heart[r][c] == '1') sb.Append(Circle(cx, cy, 5.2, "#FF3B3B", extra: "class=\"on glow\""));
                        }
                    return;
            }

            // framed rectangular screens
            var pcb = screen == "epaper" ? "#E6E8E2" : screen is "lcd" or "lcdg" ? "#1F5F4A" : "#1D4E89";
            sb.Append(Rect(26, 30, 188, 120, pcb, rx: 5));
            foreach (var (hx, hy) in new[] { (34, 38), (206, 38), (34, 142), (206, 142) })
                sb.Append(Circle(hx, hy, 3.5, "#D9A441"));
            sb.Append(Rect(40, 46, 160, 88, "#0B0D10", rx: 2));
            var bg = screen switch { "lcd" => "#2340C8", "lcdg" => "#9DBA3A", "epaper" => "#F1F1EC", "oled" => "#04060A", _ => "#101827" };
            var fg = screen switch { "lcd" => "#E8F0FF", "lcdg" => "#1C2A0A", "epaper" => "#1A1A1A", "oled" => "#7CE7FF", _ => "#FFFFFF" };

            sb.Append(screen == "epaper" ? "<g>" : "<g class=\"on\">");
            sb.Append(Rect(44, 50, 152, 80, bg, rx: 1));
            if (screen is "lcd" or "lcdg")
            {
                sb.Append(Mono(52, 80, "HardwareHub", 14, fg));
                sb.Append(Mono(52, 108, "T=24.6C  OK", 14, fg));
            }
            else if (screen is "oled" or "epaper")
            {
                sb.Append(Mono(54, 72, "TEMP", 9, fg));
                sb.Append(Text(150, 104, "24.6°", 26, fg, bold: true));
                sb.Append($"<path d=\"M54 118 l10 -8 l10 4 l10 -12 l10 6 l10 -10\" fill=\"none\" stroke=\"{fg}\" stroke-width=\"2\"/>");
            }
            else
            {
                sb.Append("<rect x=\"44\" y=\"50\" width=\"152\" height=\"80\" fill=\"url(#tftg)\" />");
                sb.Append("<defs><linearGradient id=\"tftg\" x1=\"0\" y1=\"0\" x2=\"1\" y2=\"1\"><stop offset=\"0\" stop-color=\"#2F6BFF\"/><stop offset=\".55\" stop-color=\"#1F5F4A\"/><stop offset=\"1\" stop-color=\"#D9A441\"/></linearGradient></defs>");
                sb.Append(Circle(90, 92, 18, "#F4F5F0", extra: "opacity=\".9\""));
                sb.Append(Rect(120, 74, 60, 8, "#F4F5F0", rx: 4, extra: "opacity=\".9\"")).Append(Rect(120, 90, 44, 8, "#F4F5F0", rx: 4, extra: "opacity=\".6\""));
            }
            sb.Append("</g>");
            if (screen != "epaper") sb.Append(Rect(44, 50, 152, 80, "#000", extra: "class=\"off-mask\" opacity=\".55\""));
        }

        private static void Seg(StringBuilder sb, int x, int y, bool dot)
        {
            // segments for "8"
            string[] segs = { $"M{x + 4} {y} h18", $"M{x + 24} {y + 3} v22", $"M{x + 24} {y + 31} v22", $"M{x + 4} {y + 56} h18", $"M{x + 2} {y + 31} v22", $"M{x + 2} {y + 3} v22", $"M{x + 4} {y + 28} h18" };
            foreach (var s in segs)
            {
                sb.Append($"<path d=\"{s}\" stroke=\"#3A1214\" stroke-width=\"5\" stroke-linecap=\"round\"/>");
                sb.Append($"<path class=\"on glow\" d=\"{s}\" stroke=\"#FF3B3B\" stroke-width=\"5\" stroke-linecap=\"round\"/>");
            }
            if (dot) sb.Append(Circle(x + 32, y + 56, 3, "#FF3B3B", extra: "class=\"on glow\""));
        }

        private static void Motor(StringBuilder sb, string shape)
        {
            switch (shape)
            {
                case "gear":
                    sb.Append(Rect(30, 58, 110, 64, "#F2C230", rx: 6));
                    sb.Append(Rect(140, 66, 70, 48, "#C9CED6", rx: 10)).Append(Rect(204, 80, 10, 20, "#8B939D", rx: 2));
                    sb.Append(Circle(78, 90, 22, "#E0AF18"));
                    sb.Append($"<g class=\"spin\" style=\"transform-origin:78px 90px\"><rect x=\"74\" y=\"62\" width=\"8\" height=\"56\" fill=\"#FFFFFF\" rx=\"2\"/><rect x=\"50\" y=\"86\" width=\"56\" height=\"8\" fill=\"#FFFFFF\" rx=\"2\"/></g>");
                    sb.Append(Circle(78, 90, 6, "#2B2F36"));
                    break;
                case "nema":
                    sb.Append(Rect(56, 34, 112, 112, "#2B2F36", rx: 8)).Append(Rect(64, 42, 96, 96, "#B9C0C8", rx: 6));
                    sb.Append(Circle(112, 90, 26, "#8B939D")).Append(Circle(112, 90, 10, "#C9CED6"));
                    foreach (var (hx, hy) in new[] { (74, 52), (150, 52), (74, 128), (150, 128) }) sb.Append(Circle(hx, hy, 4, "#2B2F36"));
                    sb.Append($"<g class=\"spin step\" style=\"transform-origin:112px 90px\"><rect x=\"109\" y=\"76\" width=\"6\" height=\"14\" fill=\"#E9ECEF\"/></g>");
                    sb.Append($"<path d=\"M168 70 h34 M168 80 h34 M168 100 h34 M168 110 h34\" stroke-width=\"3\" stroke=\"#E5383B\"/><path d=\"M168 80 h34\" stroke=\"#2F6BFF\" stroke-width=\"3\"/><path d=\"M168 100 h34\" stroke=\"#2BB673\" stroke-width=\"3\"/>");
                    break;
                case "stepper":
                    sb.Append(Circle(100, 92, 52, "#B9C0C8")).Append(Circle(100, 92, 44, "#9AA3AD"));
                    sb.Append(Rect(46, 46, 108, 10, "#B9C0C8", rx: 5));
                    sb.Append(Rect(140, 110, 60, 24, "#1D4E89", rx: 3)).Append(Text(170, 126, "ULN2003", 8, "#fff"));
                    sb.Append($"<g class=\"spin step\" style=\"transform-origin:100px 80px\"><circle cx=\"100\" cy=\"80\" r=\"10\" fill=\"#F2C230\"/><rect x=\"97\" y=\"70\" width=\"6\" height=\"10\" fill=\"#C9CED6\"/></g>");
                    break;
                case "fan":
                    sb.Append(Rect(40, 20, 140, 140, "#1A1C20", rx: 12)).Append(Circle(110, 90, 62, "#0E0F12"));
                    sb.Append("<g class=\"spin fast\" style=\"transform-origin:110px 90px\">");
                    for (var i = 0; i < 7; i++)
                        sb.Append($"<path d=\"M110 90 q20 -40 46 -36 q-14 26 -46 36z\" fill=\"#2B2F36\" transform=\"rotate({i * 51} 110 90)\"/>");
                    sb.Append("</g>").Append(Circle(110, 90, 18, "#2B2F36")).Append(Circle(110, 90, 10, "#3A3F47"));
                    break;
                case "pump":
                    sb.Append(Rect(50, 50, 100, 80, "#2B2F36", rx: 14)).Append(Circle(100, 90, 26, "#3A3F47"));
                    sb.Append(Rect(150, 76, 50, 14, "#C9CED6", rx: 7)).Append(Rect(150, 96, 50, 10, "#C9CED6", rx: 5, extra: "opacity=\".6\""));
                    sb.Append($"<path class=\"wave on\" d=\"M204 83 q8 -6 16 0 t16 0\" />");
                    break;
                case "solenoid":
                    sb.Append(Rect(60, 50, 90, 80, "#B9C0C8", rx: 4)).Append(Rect(70, 60, 70, 60, "#C8793A", rx: 3));
                    sb.Append($"<g class=\"push\"><rect x=\"150\" y=\"82\" width=\"44\" height=\"16\" fill=\"#8B939D\" rx=\"2\"/></g>");
                    break;
                case "coin":
                    sb.Append(Circle(110, 90, 46, "#B9C0C8")).Append(Circle(110, 90, 38, "#C9CED6"));
                    sb.Append("<path d=\"M110 136 q40 10 60 -10 M110 136 q36 20 70 0\" stroke=\"#E5383B\" stroke-width=\"3\" fill=\"none\"/>");
                    sb.Append("<g class=\"buzz\"><circle cx=\"110\" cy=\"90\" r=\"52\" fill=\"none\" stroke=\"#4DA3FF\" stroke-width=\"1.5\" class=\"on\"/></g>");
                    break;
                case "bldc":
                    sb.Append(Circle(110, 90, 54, "#2B2F36")).Append(Circle(110, 90, 46, "#B9C0C8"));
                    sb.Append("<g class=\"spin fast\" style=\"transform-origin:110px 90px\">");
                    for (var i = 0; i < 6; i++) sb.Append($"<rect x=\"106\" y=\"48\" width=\"8\" height=\"24\" fill=\"#2B2F36\" transform=\"rotate({i * 60} 110 90)\"/>");
                    sb.Append("</g>").Append(Circle(110, 90, 10, "#F2C230"));
                    break;
                case "esc":
                    sb.Append(Rect(40, 60, 150, 60, "#2F6BFF", rx: 8)).Append(Text(115, 96, "30A ESC", 14, "#fff", bold: true));
                    sb.Append("<path d=\"M190 76 h30 M190 90 h30 M190 104 h30\" stroke=\"#2B2F36\" stroke-width=\"4\"/><path d=\"M40 80 h-24 M40 100 h-24\" stroke=\"#E5383B\" stroke-width=\"4\"/><path d=\"M40 100 h-24\" stroke=\"#14213D\" stroke-width=\"4\"/>");
                    break;
                default: // plain DC can
                    sb.Append(Rect(50, 56, 120, 68, "#C9CED6", rx: 30)).Append(Rect(150, 62, 20, 56, "#B9C0C8", rx: 8));
                    sb.Append(Rect(170, 86, 30, 8, "#8B939D", rx: 2));
                    sb.Append("<g class=\"spin fast\" style=\"transform-origin:200px 90px\"><rect x=\"198\" y=\"78\" width=\"4\" height=\"24\" fill=\"#D9A441\"/></g>");
                    sb.Append(Rect(40, 76, 12, 8, "#D9A441")).Append(Rect(40, 96, 12, 8, "#D9A441"));
                    break;
            }
        }

        private static void Servo(StringBuilder sb)
        {
            sb.Append(Rect(56, 60, 128, 64, "#2F6BFF", rx: 4)).Append(Rect(40, 76, 160, 10, "#2F6BFF", rx: 3));
            sb.Append(Circle(92, 60, 20, "#2F6BFF")).Append(Circle(92, 60, 8, "#F4F5F0"));
            sb.Append("<g class=\"sweep\" style=\"transform-origin:92px 60px\"><path d=\"M92 60 L92 20\" stroke=\"#F4F5F0\" stroke-width=\"10\" stroke-linecap=\"round\"/></g>");
            sb.Append(Circle(92, 60, 4, "#2B2F36"));
            sb.Append("<path d=\"M184 110 q20 0 30 20\" stroke=\"#8B4513\" stroke-width=\"3\" fill=\"none\"/><path d=\"M184 114 q18 0 26 20\" stroke=\"#E5383B\" stroke-width=\"3\" fill=\"none\"/><path d=\"M184 118 q16 0 22 20\" stroke=\"#F38B2A\" stroke-width=\"3\" fill=\"none\"/>");
        }

        private static void Wireless(StringBuilder sb, string label)
        {
            sb.Append(Rect(56, 34, 128, 112, "#1D4E89", rx: 5));
            // meander antenna
            sb.Append("<path class=\"antenna\" d=\"M68 48 h20 v12 h-14 v12 h14 v12 h-14 v12 h14\" fill=\"none\" stroke=\"#D9A441\" stroke-width=\"3\"/>");
            sb.Append(Rect(104, 54, 64, 54, "#C9CED6", rx: 3)).Append(Rect(108, 58, 56, 46, "#B9C0C8", rx: 2));
            sb.Append(Text(136, 85, Short(label, 6), 9, "#14213D", bold: true));
            for (var i = 0; i < 8; i++) sb.Append(Rect(66 + i * 14, 136, 6, 14, "#C9CED6"));
            sb.Append("<g class=\"on radio\"><path d=\"M40 30 a24 24 0 0 1 0 34\" /><path d=\"M30 22 a36 36 0 0 1 0 50\" /></g>");
            sb.Append(Rect(150, 118, 7, 4, "#1C3A5A")).Append(Rect(150, 118, 7, 4, "#4DA3FF", extra: "class=\"on blink\""));
        }

        private static void Battery(StringBuilder sb, string kind, string voltage, string capacity)
        {
            switch (kind)
            {
                case "coin":
                    sb.Append(Circle(120, 90, 54, "#B9C0C8")).Append(Circle(120, 90, 46, "#D3D8DE"));
                    sb.Append(Text(120, 88, "CR2032", 14, "#14213D", bold: true)).Append(Text(120, 106, "3V  +", 11, "#14213D"));
                    break;
                case "9v":
                    sb.Append(Rect(80, 40, 80, 120, "#14213D", rx: 6)).Append(Rect(80, 40, 80, 40, "#D9A441", rx: 6));
                    sb.Append(Circle(104, 32, 8, "#C9CED6")).Append(Rect(128, 24, 16, 16, "#C9CED6", rx: 2));
                    sb.Append(Text(120, 120, "9V", 26, "#F4F5F0", bold: true));
                    break;
                case "lipo":
                    sb.Append(Rect(40, 46, 150, 88, "#C9CED6", rx: 8)).Append(Rect(48, 54, 134, 72, "#B9C0C8", rx: 4));
                    sb.Append(Text(115, 86, voltage, 16, "#14213D", bold: true)).Append(Text(115, 108, capacity, 12, "#14213D"));
                    sb.Append("<path d=\"M190 76 h28 M190 96 h28\" stroke=\"#E5383B\" stroke-width=\"4\"/><path d=\"M190 96 h28\" stroke=\"#14213D\" stroke-width=\"4\"/>");
                    break;
                case "holder":
                    sb.Append(Rect(30, 50, 180, 80, "#1A1C20", rx: 4));
                    sb.Append(Rect(40, 60, 160, 26, "#2F6BFF", rx: 13)).Append(Rect(40, 94, 160, 26, "#2F6BFF", rx: 13));
                    sb.Append("<path d=\"M210 70 q14 0 14 -20 M210 110 q14 0 14 20\" stroke=\"#E5383B\" stroke-width=\"3\" fill=\"none\"/>");
                    break;
                default: // 18650
                    sb.Append(Rect(32, 62, 170, 56, "#2F6BFF", rx: 10)).Append(Rect(202, 76, 10, 28, "#C9CED6", rx: 2));
                    sb.Append(Rect(32, 62, 26, 56, "#14213D", rx: 10));
                    sb.Append(Text(120, 88, "18650", 14, "#F4F5F0", bold: true)).Append(Text(120, 106, capacity, 11, "#F4F5F0"));
                    break;
            }
            // charge level indicator, fills when powered
            sb.Append("<g class=\"on charge\"><rect x=\"60\" y=\"150\" width=\"120\" height=\"8\" rx=\"4\" fill=\"#2BB673\"/></g>");
        }

        private static readonly string[] BandColors = { "#1A1A1A", "#7A4A1E", "#E5383B", "#F38B2A", "#F2C230", "#2BB673", "#2F6BFF", "#8B5CF6", "#8B939D", "#F4F5F0" };

        private static void Resistor(StringBuilder sb, string value, string kind)
        {
            if (kind == "cement")
            {
                sb.Append("<path d=\"M20 90 H60 M180 90 H220\" stroke=\"#B9C0C8\" stroke-width=\"4\"/>");
                sb.Append(Rect(60, 66, 120, 48, "#F1F1EC", rx: 3)).Append(Text(120, 88, value, 14, "#14213D", bold: true)).Append(Text(120, 104, "5W", 10, "#14213D"));
                return;
            }
            if (kind == "sip")
            {
                sb.Append(Rect(40, 60, 160, 40, "#F2C230", rx: 6)).Append(Text(120, 85, "A103J", 13, "#14213D", bold: true));
                for (var i = 0; i < 9; i++) sb.Append(Rect(48 + i * 17, 100, 4, 30, "#B9C0C8"));
                return;
            }
            // lead wires + body + bands calculated from the value (4-band code)
            sb.Append("<path d=\"M14 90 H70 M170 90 H226\" stroke=\"#B9C0C8\" stroke-width=\"4\" stroke-linecap=\"round\"/>");
            sb.Append("<path d=\"M70 72 q0 -8 12 -8 h10 q6 6 12 6 h32 q6 0 12 -6 h10 q12 0 12 8 v36 q0 8 -12 8 h-10 q-6 -6 -12 -6 h-32 q-6 0 -12 6 h-10 q-12 0 -12 -8 z\" fill=\"#5BA3D9\"/>");
            var bands = ResistorBands(value);
            var xs = new[] { 86, 104, 122, 150 };
            for (var i = 0; i < 4; i++)
                sb.Append(Rect(xs[i], i is 0 or 3 ? 64 : 70, 9, i is 0 or 3 ? 52 : 40, bands[i]));
            sb.Append("<path class=\"on current\" d=\"M14 90 H226\" />");
        }

        // e.g. "4.7kΩ" -> yellow, violet, red, brown(1%)
        public static string[] ResistorBands(string value)
        {
            var m = Regex.Match(value.Replace(",", "."), @"^([\d.]+)\s*([kKM]?)");
            if (!m.Success) return new[] { BandColors[1], BandColors[0], BandColors[2], BandColors[1] };
            var ohms = double.Parse(m.Groups[1].Value, Inv) * (m.Groups[2].Value switch { "k" or "K" => 1e3, "M" => 1e6, _ => 1 });
            var exp = 0;
            while (ohms >= 100) { ohms /= 10; exp++; }
            while (ohms < 10 && exp > -2) { ohms *= 10; exp--; }
            var digits = (int)Math.Round(ohms);
            if (digits >= 100) { digits /= 10; exp++; }
            var mult = exp switch { -1 => "#D9A441", -2 => "#C9CED6", _ => BandColors[Math.Clamp(exp, 0, 9)] };
            return new[] { BandColors[digits / 10], BandColors[digits % 10], mult, BandColors[1] };
        }

        private static void Capacitor(StringBuilder sb, string kind, string value, string voltage, string inductance)
        {
            switch (kind)
            {
                case "ceramic":
                    sb.Append("<path d=\"M108 110 V160 M132 110 V160\" stroke=\"#B9C0C8\" stroke-width=\"4\"/>");
                    sb.Append(Circle(120, 78, 44, "#E2913A")).Append(Text(120, 84, CapCode(value), 18, "#5A2D0C", bold: true));
                    break;
                case "electrolytic":
                    sb.Append("<path d=\"M108 150 V172 M132 150 V166\" stroke=\"#B9C0C8\" stroke-width=\"4\"/>");
                    sb.Append(Rect(78, 22, 84, 128, "#1E3A8A", rx: 10)).Append(Rect(78, 22, 22, 128, "#C9CED6", rx: 10, extra: "opacity=\".85\""));
                    sb.Append("<path d=\"M86 50 h6 M86 80 h6 M86 110 h6\" stroke=\"#1E3A8A\" stroke-width=\"3\"/>");
                    sb.Append($"<text x=\"130\" y=\"86\" font-size=\"14\" fill=\"#F4F5F0\" font-weight=\"700\" text-anchor=\"middle\" transform=\"rotate(-90 130 86)\">{Enc(value)}</text>");
                    sb.Append($"<text x=\"150\" y=\"86\" font-size=\"10\" fill=\"#F4F5F0\" text-anchor=\"middle\" transform=\"rotate(-90 150 86)\">{Enc(voltage)}</text>");
                    sb.Append(Rect(78, 22, 84, 128, "#4DA3FF", rx: 10, extra: "class=\"on charge-fill\" opacity=\".25\""));
                    break;
                case "super":
                    sb.Append(Circle(120, 86, 54, "#C9CED6")).Append(Circle(120, 86, 44, "#2B2F36")).Append(Text(120, 92, value, 20, "#F4F5F0", bold: true));
                    break;
                case "film":
                    sb.Append("<path d=\"M100 130 V166 M140 130 V166\" stroke=\"#B9C0C8\" stroke-width=\"4\"/>");
                    sb.Append(Rect(70, 40, 100, 90, "#C0392B", rx: 6)).Append(Text(120, 90, "104J", 18, "#F4F5F0", bold: true));
                    break;
                case "crystal":
                    sb.Append("<path d=\"M100 124 V166 M140 124 V166\" stroke=\"#B9C0C8\" stroke-width=\"4\"/>");
                    sb.Append(Rect(64, 56, 112, 68, "#D3D8DE", rx: 34)).Append(Text(120, 96, value.Replace("MHz", "").Replace("kHz", "k"), 18, "#14213D", bold: true));
                    sb.Append("<path class=\"wave on\" d=\"M70 42 q6 -10 12 0 t12 0 t12 0 t12 0 t12 0 t12 0 t12 0 t12 0\" />");
                    break;
                case "toroid":
                    sb.Append(Circle(120, 90, 56, "#F2C230")).Append(Circle(120, 90, 26, "#EEF0E8"));
                    sb.Append("<circle cx=\"120\" cy=\"90\" r=\"41\" fill=\"none\" stroke=\"#C8793A\" stroke-width=\"30\" stroke-dasharray=\"3 2.5\"/>");
                    break;
                default: // inductor drum
                    sb.Append("<path d=\"M104 140 V170 M136 140 V170\" stroke=\"#B9C0C8\" stroke-width=\"4\"/>");
                    sb.Append(Rect(72, 30, 96, 18, "#2B2F36", rx: 4)).Append(Rect(72, 122, 96, 18, "#2B2F36", rx: 4));
                    sb.Append("<rect x=\"84\" y=\"48\" width=\"72\" height=\"74\" fill=\"#C8793A\"/>");
                    for (var i = 0; i < 12; i++) sb.Append($"<path d=\"M84 {52 + i * 6} H156\" stroke=\"#9A5A28\" stroke-width=\"1.5\"/>");
                    sb.Append(Text(120, 90, inductance, 12, "#14213D", bold: true));
                    break;
            }
        }

        private static string CapCode(string value)
        {
            // 100nF -> 104, 22pF -> 22, 10nF -> 103, 1nF -> 102
            var m = Regex.Match(value, @"^([\d.]+)(pF|nF|µF)$");
            if (!m.Success) return value;
            var pf = double.Parse(m.Groups[1].Value, Inv) * (m.Groups[2].Value switch { "nF" => 1e3, "µF" => 1e6, _ => 1 });
            if (pf < 100) return ((int)pf).ToString(Inv);
            var exp = 0;
            while (pf >= 100) { pf /= 10; exp++; }
            return ((int)Math.Round(pf)).ToString(Inv) + exp.ToString(Inv);
        }

        private static void Pot(StringBuilder sb, string kind)
        {
            switch (kind)
            {
                case "trimmer":
                    sb.Append(Rect(70, 50, 100, 80, "#2F6BFF", rx: 4)).Append(Circle(150, 70, 12, "#D9A441")).Append("<path d=\"M144 70 h12\" stroke=\"#7A4A1E\" stroke-width=\"3\"/>");
                    sb.Append(Text(110, 100, "103", 18, "#F4F5F0", bold: true));
                    for (var i = 0; i < 3; i++) sb.Append(Rect(88 + i * 28, 130, 4, 30, "#B9C0C8"));
                    break;
                case "slide":
                    sb.Append(Rect(20, 74, 200, 32, "#2B2F36", rx: 4)).Append(Rect(30, 88, 180, 4, "#0E0F12"));
                    sb.Append("<g class=\"slide\"><rect x=\"60\" y=\"60\" width=\"26\" height=\"60\" rx=\"4\" fill=\"#C9CED6\"/></g>");
                    break;
                case "knob":
                    foreach (var (cx, c) in new[] { (70, "#E5383B"), (120, "#2F6BFF"), (170, "#F2C230") })
                        sb.Append(Circle(cx, 90, 22, c)).Append($"<path d=\"M{cx} 90 V70\" stroke=\"#F4F5F0\" stroke-width=\"4\" stroke-linecap=\"round\"/>");
                    break;
                default:
                    for (var i = 0; i < 3; i++) sb.Append(Rect(92 + i * 24, 140, 6, 26, "#B9C0C8"));
                    sb.Append(Circle(120, 104, 46, "#2F6BFF")).Append(Circle(120, 104, 22, "#C9CED6"));
                    sb.Append("<g class=\"sweep\" style=\"transform-origin:120px 104px\"><rect x=\"110\" y=\"24\" width=\"20\" height=\"80\" rx=\"4\" fill=\"#D3D8DE\"/><path d=\"M120 30 V60\" stroke=\"#8B939D\" stroke-width=\"3\"/></g>");
                    break;
            }
        }

        private static void Transistor(StringBuilder sb, string label, string pkg)
        {
            if (pkg == "TO-220")
            {
                sb.Append(Rect(78, 14, 84, 46, "#C9CED6", rx: 3)).Append(Circle(120, 34, 9, "#EEF0E8"));
                sb.Append(Rect(78, 58, 84, 64, "#1A1C20", rx: 2)).Append(Text(120, 96, Short(label, 8), 11, "#E9ECEF", bold: true));
                for (var i = 0; i < 3; i++) sb.Append(Rect(90 + i * 28, 122, 6, 48, "#C9CED6"));
            }
            else
            {
                sb.Append("<path d=\"M78 110 V40 a42 42 0 0 1 84 0 V110 z\" fill=\"#1A1C20\"/>");
                sb.Append(Text(120, 78, Short(label, 7), 11, "#E9ECEF", bold: true));
                for (var i = 0; i < 3; i++) sb.Append(Rect(92 + i * 26, 110, 5, 60, "#C9CED6"));
            }
            sb.Append("<path class=\"on current\" d=\"M94 170 V120 M146 170 V120\" />");
        }

        private static void Diode(StringBuilder sb, string label)
        {
            sb.Append("<path d=\"M14 90 H74 M166 90 H226\" stroke=\"#B9C0C8\" stroke-width=\"4\" stroke-linecap=\"round\"/>");
            sb.Append(Rect(74, 64, 92, 52, "#1A1C20", rx: 8)).Append(Rect(146, 64, 12, 52, "#C9CED6"));
            sb.Append(Text(112, 95, Short(label, 7), 11, "#E9ECEF", bold: true));
            sb.Append("<path class=\"on current\" d=\"M14 90 H226\" />");
        }

        private static void Led(StringBuilder sb, string color, string size)
        {
            if (color is "rainbow" or "ring" or "warm")
            {
                if (color == "ring")
                {
                    sb.Append(Circle(120, 90, 62, "#1A1C20")).Append(Circle(120, 90, 42, "#EEF0E8"));
                    for (var i = 0; i < 16; i++)
                    {
                        var a = i * Math.PI / 8; var cx = 120 + 52 * Math.Cos(a); var cy = 90 + 52 * Math.Sin(a);
                        sb.Append(Rect(cx - 5, cy - 5, 10, 10, "#F4F5F0", rx: 1));
                        sb.Append(Rect(cx - 5, cy - 5, 10, 10, $"hsl({i * 22},90%,55%)", rx: 1, extra: $"class=\"on glow chase\" style=\"animation-delay:{(i * 0.06).ToString(Inv)}s\""));
                    }
                    return;
                }
                sb.Append(Rect(10, 70, 220, 40, "#F4F5F0", rx: 3));
                for (var i = 0; i < 7; i++)
                {
                    var x = 20 + i * 30;
                    sb.Append(Rect(x, 80, 18, 18, "#E1E3DC", rx: 2));
                    var c = color == "warm" ? "#FFC870" : $"hsl({i * 50},90%,58%)";
                    sb.Append(Rect(x, 80, 18, 18, c, rx: 2, extra: $"class=\"on glow chase\" style=\"animation-delay:{(i * 0.08).ToString(Inv)}s\""));
                }
                sb.Append("<path d=\"M10 74 H230 M10 106 H230\" stroke=\"#D9A441\" stroke-width=\"1.5\"/>");
                return;
            }

            var hex = color switch { "rgb" => "#FF4D9A", "white" => "#F4F7FF", "laser" => "#FF2D2D", _ => color.StartsWith('#') ? color : "#E5383B" };
            var r = size.StartsWith("10") ? 34 : size.StartsWith("3") ? 22 : 28;
            if (color == "laser")
            {
                sb.Append(Rect(40, 70, 90, 40, "#C9CED6", rx: 6)).Append(Rect(130, 78, 18, 24, "#B9C0C8", rx: 3));
                sb.Append("<path class=\"on beam\" d=\"M148 90 H236\" stroke=\"#FF2D2D\" stroke-width=\"3\"/>");
                return;
            }
            // legs: anode longer
            sb.Append("<path d=\"M108 120 V174 M132 120 V162\" stroke=\"#B9C0C8\" stroke-width=\"4\"/>");
            sb.Append($"<path d=\"M{120 - r} 120 V{90 - r / 2} a{r} {r} 0 0 1 {2 * r} 0 V120 z\" fill=\"{hex}\" opacity=\".55\"/>");
            sb.Append(Rect(120 - r - 4, 116, 2 * r + 8, 8, hex, rx: 2, extra: "opacity=\".7\""));
            sb.Append($"<path d=\"M110 116 V84 l8 -6\" stroke=\"#8B939D\" stroke-width=\"2\" fill=\"none\"/><path d=\"M130 116 V80 h-8\" stroke=\"#8B939D\" stroke-width=\"2\" fill=\"none\"/>");
            if (color == "rgb")
                sb.Append($"<g class=\"on\"><circle cx=\"120\" cy=\"{88 - r / 3}\" r=\"{r + 14}\" fill=\"url(#rgbglow)\"/><defs><radialGradient id=\"rgbglow\"><stop offset=\"0\" stop-color=\"#fff\"/><stop offset=\".4\" stop-color=\"#FF4D9A\" class=\"hue\"/><stop offset=\"1\" stop-color=\"#FF4D9A\" stop-opacity=\"0\"/></radialGradient></defs></g>");
            else
                sb.Append($"<circle class=\"on glow\" cx=\"120\" cy=\"{88 - r / 3}\" r=\"{r + 12}\" fill=\"{hex}\" opacity=\".55\" />");
        }

        private static void Breadboard(StringBuilder sb, string kind)
        {
            if (kind == "perf")
            {
                sb.Append(Rect(30, 30, 180, 120, "#1F5F4A", rx: 3));
                for (var r = 0; r < 10; r++)
                    for (var c = 0; c < 15; c++)
                        sb.Append(Circle(42 + c * 11, 40 + r * 11, 3, "#D9A441"));
                sb.Append("<path class=\"trace on\" d=\"M42 62 H130 V128\" />");
                return;
            }
            var cols = kind == "full" ? 30 : kind == "half" ? 15 : 9;
            var bw = kind == "full" ? 220 : kind == "half" ? 150 : 100;
            var x = (W - bw) / 2;
            sb.Append(Rect(x, 30, bw, 120, kind == "mini" ? "#F2C230" : "#F4F5F0", rx: 4));
            if (kind != "mini")
            {
                sb.Append($"<path d=\"M{x + 6} 38 H{x + bw - 6}\" stroke=\"#E5383B\" stroke-width=\"1.5\"/><path d=\"M{x + 6} 142 H{x + bw - 6}\" stroke=\"#2F6BFF\" stroke-width=\"1.5\"/>");
                for (var c = 0; c < cols; c++) { sb.Append(Circle(x + 10 + c * ((bw - 20) / (double)(cols - 1)), 44, 1.6, "#5B6169")); sb.Append(Circle(x + 10 + c * ((bw - 20) / (double)(cols - 1)), 136, 1.6, "#5B6169")); }
            }
            sb.Append(Rect(x + 4, 86, bw - 8, 8, "#E1E3DC"));
            for (var c = 0; c < cols; c++)
                for (var r = 0; r < 10; r++)
                {
                    var cy = r < 5 ? 54 + r * 6.5 : 98 + (r - 5) * 6.5;
                    sb.Append(Circle(x + 10 + c * ((bw - 20) / (double)(cols - 1)), cy, 1.6, "#5B6169"));
                }
            sb.Append($"<path class=\"on jumper\" d=\"M{x + 24} 60 q30 -26 60 0\" stroke=\"#2BB673\"/><path class=\"on jumper\" d=\"M{x + bw / 2} 110 q20 22 40 0\" stroke=\"#E5383B\"/>");
        }

        private static void Cable(StringBuilder sb, string kind)
        {
            switch (kind)
            {
                case "spool":
                    sb.Append(Circle(120, 90, 62, "#2B2F36")).Append(Circle(120, 90, 50, "#E5383B")).Append(Circle(120, 90, 16, "#EEF0E8"));
                    for (var i = 0; i < 6; i++) sb.Append($"<circle cx=\"120\" cy=\"90\" r=\"{22 + i * 4.5}\" fill=\"none\" stroke=\"#B32D2F\" stroke-width=\"1\"/>");
                    sb.Append("<path d=\"M170 60 q40 -10 56 -40\" stroke=\"#E5383B\" stroke-width=\"4\" fill=\"none\"/>");
                    return;
                case "usb":
                    sb.Append("<path d=\"M40 90 C90 20 150 160 200 90\" stroke=\"#1A1C20\" stroke-width=\"8\" fill=\"none\"/>");
                    sb.Append(Rect(14, 76, 34, 28, "#C9CED6", rx: 3)).Append(Rect(196, 80, 30, 20, "#1A1C20", rx: 6));
                    sb.Append("<path class=\"on data\" d=\"M40 90 C90 20 150 160 200 90\" />");
                    return;
                case "shrink":
                    var cs = new[] { "#1A1C20", "#E5383B", "#2F6BFF", "#2BB673", "#F2C230", "#F4F5F0" };
                    for (var i = 0; i < 6; i++) sb.Append(Rect(30 + i * 30, 40 + (i % 2) * 10, 18 + i * 2, 100 - (i % 2) * 20, cs[i], rx: 4));
                    return;
            }
            var colors = new[] { "#E5383B", "#F38B2A", "#F2C230", "#2BB673", "#2F6BFF", "#8B5CF6", "#1A1C20", "#F4F5F0" };
            for (var i = 0; i < 8; i++)
            {
                var y1 = 40 + i * 14;
                sb.Append($"<path d=\"M40 {y1} C100 {y1 - 30} 140 {y1 + 40} 200 {y1}\" stroke=\"{colors[i]}\" stroke-width=\"4\" fill=\"none\"/>");
                sb.Append(Rect(22, y1 - 5, 18, 10, "#1A1C20", rx: 1)).Append(Rect(200, y1 - 5, 18, 10, "#1A1C20", rx: 1));
                if (kind is "mm" or "mf") sb.Append(Rect(12, y1 - 1.2, 10, 2.4, "#C9CED6"));
                if (kind is "mm") sb.Append(Rect(218, y1 - 1.2, 10, 2.4, "#C9CED6"));
            }
        }

        private static void Header(StringBuilder sb, string kind)
        {
            switch (kind)
            {
                case "terminal":
                    for (var i = 0; i < 3; i++)
                    {
                        var x = 54 + i * 46;
                        sb.Append(Rect(x, 50, 44, 80, "#2F6BFF", rx: 2)).Append(Circle(x + 22, 74, 12, "#C9CED6")).Append($"<path d=\"M{x + 14} 74 h16\" stroke=\"#5B6169\" stroke-width=\"3\"/>");
                        sb.Append(Rect(x + 12, 104, 20, 18, "#14213D", rx: 2));
                    }
                    return;
                case "jst":
                    sb.Append(Rect(50, 60, 140, 50, "#F4F5F0", rx: 3)).Append(Rect(58, 68, 124, 34, "#E1E3DC", rx: 2));
                    for (var i = 0; i < 5; i++) sb.Append(Rect(66 + i * 24, 76, 10, 18, "#C9CED6"));
                    var cs = new[] { "#E5383B", "#1A1C20", "#F2C230", "#2BB673", "#2F6BFF" };
                    for (var i = 0; i < 5; i++) sb.Append($"<path d=\"M{71 + i * 24} 110 V170\" stroke=\"{cs[i]}\" stroke-width=\"4\"/>");
                    return;
                case "xt60":
                    sb.Append(Rect(56, 54, 60, 72, "#F2C230", rx: 10)).Append(Rect(124, 54, 60, 72, "#F2C230", rx: 10));
                    sb.Append(Circle(86, 78, 9, "#D9A441")).Append(Circle(86, 104, 9, "#D9A441")).Append(Circle(154, 78, 9, "#14213D")).Append(Circle(154, 104, 9, "#14213D"));
                    return;
                case "socket":
                    sb.Append(Rect(50, 50, 140, 80, "#1A1C20", rx: 3)).Append(Rect(66, 66, 108, 48, "#EEF0E8"));
                    for (var i = 0; i < 4; i++) { sb.Append(Rect(60 + i * 34, 54, 18, 8, "#D9A441")); sb.Append(Rect(60 + i * 34, 118, 18, 8, "#D9A441")); }
                    return;
            }
            var female = kind == "female";
            sb.Append(Rect(20, 76, 200, 28, "#1A1C20", rx: 2));
            for (var i = 0; i < 12; i++)
            {
                var x = 26 + i * 16.4;
                if (female) sb.Append(Rect(x + 2, 84, 8, 12, "#0B0C0E"));
                else sb.Append(Rect(x + 3.5, 40, 5, 100, "#D9A441")).Append(Rect(x + 3.5, 40, 5, 100, "#FFE08A", extra: "class=\"on glow\" opacity=\".6\""));
            }
        }

        private static void Switch(StringBuilder sb, string kind)
        {
            switch (kind)
            {
                case "keypad":
                    sb.Append(Rect(50, 24, 140, 132, "#1A1C20", rx: 6));
                    var keys = "123A456B789C*0#D";
                    for (var i = 0; i < 16; i++)
                    {
                        int r = i / 4, c = i % 4;
                        sb.Append(Rect(58 + c * 33, 32 + r * 31, 26, 24, c == 3 ? "#E5383B" : "#2F6BFF", rx: 3, extra: i == 5 ? "class=\"press\"" : ""));
                        sb.Append(Text(71 + c * 33, 48 + r * 31, keys[i].ToString(), 11, "#F4F5F0", bold: true));
                    }
                    return;
                case "arcade":
                    sb.Append("<ellipse cx=\"120\" cy=\"120\" rx=\"64\" ry=\"22\" fill=\"#1A1C20\"/>");
                    sb.Append("<g class=\"press\"><ellipse cx=\"120\" cy=\"100\" rx=\"50\" ry=\"18\" fill=\"#B32D2F\"/><rect x=\"70\" y=\"80\" width=\"100\" height=\"20\" fill=\"#E5383B\"/><ellipse cx=\"120\" cy=\"80\" rx=\"50\" ry=\"18\" fill=\"#FF5A5D\"/></g>");
                    return;
                case "toggle":
                    sb.Append(Rect(80, 90, 80, 50, "#2B2F36", rx: 4)).Append(Circle(120, 90, 18, "#C9CED6"));
                    sb.Append("<g class=\"flip\" style=\"transform-origin:120px 90px\"><rect x=\"115\" y=\"30\" width=\"10\" height=\"60\" rx=\"5\" fill=\"#D3D8DE\"/></g>");
                    for (var i = 0; i < 3; i++) sb.Append(Rect(96 + i * 22, 140, 6, 26, "#D9A441"));
                    return;
                case "rocker":
                    sb.Append(Rect(70, 50, 100, 80, "#1A1C20", rx: 4));
                    sb.Append("<g class=\"flip-rock\" style=\"transform-origin:120px 90px\"><path d=\"M80 60 H160 V120 H80z\" fill=\"#E5383B\"/><text x=\"104\" y=\"96\" font-size=\"18\" fill=\"#F4F5F0\" font-weight=\"700\">I</text><circle cx=\"138\" cy=\"90\" r=\"7\" fill=\"none\" stroke=\"#F4F5F0\" stroke-width=\"2.5\"/></g>");
                    return;
                case "joystick":
                    sb.Append(Rect(50, 40, 140, 110, "#1D4E89", rx: 5)).Append(Rect(72, 54, 96, 82, "#2B2F36", rx: 6));
                    sb.Append("<g class=\"wiggle\" style=\"transform-origin:120px 95px\"><circle cx=\"120\" cy=\"95\" r=\"30\" fill=\"#1A1C20\"/><circle cx=\"120\" cy=\"95\" r=\"22\" fill=\"#3A3F47\"/></g>");
                    return;
                case "slide":
                    sb.Append(Rect(60, 66, 120, 44, "#C9CED6", rx: 3)).Append(Rect(74, 78, 92, 20, "#2B2F36"));
                    sb.Append("<g class=\"slide\"><rect x=\"80\" y=\"60\" width=\"28\" height=\"34\" rx=\"3\" fill=\"#1A1C20\"/></g>");
                    for (var i = 0; i < 3; i++) sb.Append(Rect(90 + i * 26, 110, 5, 40, "#C9CED6"));
                    return;
                case "limit":
                    sb.Append(Rect(70, 70, 110, 64, "#1A1C20", rx: 4)).Append("<g class=\"flip\" style=\"transform-origin:84px 70px\"><path d=\"M84 70 L190 40\" stroke=\"#C9CED6\" stroke-width=\"5\"/><circle cx=\"190\" cy=\"40\" r=\"8\" fill=\"#2B2F36\"/></g>");
                    for (var i = 0; i < 3; i++) sb.Append(Rect(86 + i * 34, 134, 8, 26, "#D9A441"));
                    return;
                case "reed":
                    sb.Append("<path d=\"M14 90 H80 M160 90 H226\" stroke=\"#B9C0C8\" stroke-width=\"3\"/>");
                    sb.Append(Rect(70, 72, 100, 36, "#DDEFF2", rx: 18, extra: "opacity=\".8\""));
                    sb.Append("<path d=\"M80 90 H124\" stroke=\"#8B939D\" stroke-width=\"3\"/><g class=\"flip-reed\" style=\"transform-origin:160px 90px\"><path d=\"M118 86 H160\" stroke=\"#8B939D\" stroke-width=\"3\"/></g>");
                    return;
            }
            // tactile
            sb.Append(Rect(70, 50, 100, 100, "#2B2F36", rx: 4)).Append(Rect(78, 58, 84, 84, "#C9CED6", rx: 3));
            foreach (var (hx, hy) in new[] { (88, 68), (152, 68), (88, 132), (152, 132) }) sb.Append(Circle(hx, hy, 4, "#8B939D"));
            sb.Append("<g class=\"press\">").Append(Circle(120, 100, 26, "#1A1C20")).Append(Circle(120, 100, 20, "#2B2F36")).Append("</g>");
            sb.Append("<path d=\"M74 150 V170 M166 150 V170\" stroke=\"#C9CED6\" stroke-width=\"5\"/>");
        }

        private static void Relay(StringBuilder sb, string kind)
        {
            if (kind == "ssr")
            {
                sb.Append(Rect(50, 30, 140, 120, "#1A1C20", rx: 6)).Append(Rect(60, 40, 120, 70, "#F4F5F0", rx: 3));
                sb.Append(Text(120, 70, "SSR-40DA", 14, "#14213D", bold: true)).Append(Text(120, 92, "AC 24-380V", 9, "#14213D"));
                foreach (var cx in new[] { 74, 166 }) { sb.Append(Circle(cx, 128, 10, "#C9CED6")); }
                sb.Append(Rect(112, 120, 16, 8, "#5A1C1C")).Append(Rect(112, 120, 16, 8, "#FF4D4F", extra: "class=\"on glow\""));
                return;
            }
            var n = kind switch { "8" => 4, "4" => 4, "2" => 2, _ => 1 };
            if (kind == "bare")
            {
                sb.Append(Rect(64, 40, 112, 92, "#2F6BFF", rx: 3)).Append(Text(120, 80, "SRD-05VDC", 11, "#F4F5F0", bold: true)).Append(Text(120, 98, "10A 250VAC", 9, "#F4F5F0"));
                for (var i = 0; i < 5; i++) sb.Append(Rect(76 + i * 20, 132, 5, 30, "#C9CED6"));
                return;
            }
            var bw = 40 + n * 40;
            var x = (W - bw) / 2;
            sb.Append(Rect(x, 30, bw, 124, "#1D4E89", rx: 5));
            for (var i = 0; i < n; i++)
            {
                var rx = x + 12 + i * 40;
                sb.Append(Rect(rx, 44, 32, 56, "#2F6BFF", rx: 2)).Append(Text(rx + 16, 76, "K" + (i + 1), 9, "#F4F5F0", bold: true));
                sb.Append(Rect(rx + 2, 110, 28, 18, "#2F6BFF", rx: 1)).Append(Circle(rx + 9, 119, 4, "#C9CED6")).Append(Circle(rx + 23, 119, 4, "#C9CED6"));
                sb.Append(Rect(rx + 12, 136, 7, 4, "#5A1C1C")).Append(Rect(rx + 12, 136, 7, 4, "#FF4D4F", extra: $"class=\"on glow click\" style=\"animation-delay:{(i * 0.15).ToString(Inv)}s\""));
            }
        }

        private static void Tool(StringBuilder sb, string kind)
        {
            switch (kind)
            {
                case "iron":
                    sb.Append("<path d=\"M30 150 L120 60\" stroke=\"#1A1C20\" stroke-width=\"26\" stroke-linecap=\"round\"/><path d=\"M120 60 L170 10\" stroke=\"#C9CED6\" stroke-width=\"10\"/><path d=\"M170 10 L186 -6\" stroke=\"#8B939D\" stroke-width=\"5\"/>");
                    sb.Append("<path d=\"M60 120 L100 80\" stroke=\"#E5383B\" stroke-width=\"26\" stroke-linecap=\"butt\" opacity=\".85\"/>");
                    sb.Append("<g class=\"on heat\"><circle cx=\"172\" cy=\"8\" r=\"14\" fill=\"#FF7A1A\" opacity=\".5\"/><path d=\"M190 30 q8 -8 0 -16 q-8 -8 0 -16\" stroke=\"#8B939D\" stroke-width=\"2\" fill=\"none\" class=\"smoke\"/></g>");
                    return;
                case "station":
                case "psu":
                    sb.Append(Rect(30, 40, 180, 110, kind == "psu" ? "#2B2F36" : "#1D4E89", rx: 8)).Append(Rect(44, 54, 90, 40, "#0B0D10", rx: 3));
                    sb.Append("<g class=\"on\">").Append(Mono(52, 82, kind == "psu" ? "12.00V" : "350°C", 18, kind == "psu" ? "#2BB673" : "#FF7A1A")).Append("</g>");
                    sb.Append(Circle(170, 74, 16, "#C9CED6")).Append(Circle(170, 120, 10, "#E5383B")).Append(Circle(140, 120, 10, "#14213D"));
                    sb.Append(Rect(52, 110, 40, 16, "#C9CED6", rx: 3));
                    return;
                case "meter":
                    sb.Append(Rect(64, 14, 112, 156, "#F2C230", rx: 12)).Append(Rect(74, 24, 92, 140, "#2B2F36", rx: 8));
                    sb.Append(Rect(82, 32, 76, 36, "#9DBA3A", rx: 3)).Append("<g class=\"on\">").Append(Mono(88, 58, "4.98V", 16, "#1C2A0A")).Append("</g>");
                    sb.Append(Circle(120, 106, 24, "#1A1C20")).Append("<g class=\"sweep\" style=\"transform-origin:120px 106px\"><rect x=\"116\" y=\"84\" width=\"8\" height=\"22\" fill=\"#C9CED6\" rx=\"2\"/></g>");
                    foreach (var (cx, c) in new[] { (92, "#1A1C20"), (120, "#E5383B"), (148, "#E5383B") }) sb.Append(Circle(cx, 148, 6, c));
                    return;
                case "scope":
                case "analyzer":
                    sb.Append(Rect(26, 28, 188, 124, "#2B2F36", rx: 8)).Append(Rect(38, 40, 124, 90, "#0B0D10", rx: 3));
                    for (var i = 1; i < 6; i++) sb.Append($"<path d=\"M{38 + i * 20.6} 40 V130 M38 {40 + i * 15} H162\" stroke=\"#1D2A3A\" stroke-width=\"1\"/>");
                    sb.Append(kind == "scope"
                        ? "<path class=\"on scope-wave\" d=\"M38 85 q10 -36 20 0 t20 0 t20 0 t20 0 t20 0 t20 0 t20 0\" />"
                        : "<path class=\"on scope-wave\" d=\"M38 70 h16 v-14 h16 v14 h16 v-14 h16 v14 h16 v-14 h16 v14 h12 M38 110 h30 v-14 h30 v14 h30 v-14 h34\" />");
                    for (var i = 0; i < 4; i++) sb.Append(Circle(188, 56 + i * 22, 7, i == 0 ? "#F2C230" : "#C9CED6"));
                    return;
                case "solder":
                    sb.Append(Circle(110, 90, 58, "#1D4E89")).Append(Circle(110, 90, 46, "#C9CED6")).Append(Circle(110, 90, 18, "#1D4E89"));
                    for (var i = 0; i < 5; i++) sb.Append($"<circle cx=\"110\" cy=\"90\" r=\"{24 + i * 4.5}\" fill=\"none\" stroke=\"#9AA3AD\" stroke-width=\"1\"/>");
                    sb.Append("<path d=\"M156 60 q30 -20 70 -10\" stroke=\"#C9CED6\" stroke-width=\"3\" fill=\"none\"/>");
                    return;
                case "flux":
                    sb.Append(Rect(60, 70, 120, 70, "#C9CED6", rx: 6)).Append("<ellipse cx=\"120\" cy=\"70\" rx=\"60\" ry=\"16\" fill=\"#D3D8DE\"/>").Append("<ellipse cx=\"120\" cy=\"70\" rx=\"48\" ry=\"11\" fill=\"#C8A04A\"/>");
                    sb.Append(Text(120, 112, "FLUX", 16, "#14213D", bold: true));
                    return;
                case "hands":
                    sb.Append(Rect(50, 140, 140, 24, "#1A1C20", rx: 4)).Append("<path d=\"M120 140 V60 M120 70 L60 40 M120 70 L180 40\" stroke=\"#C9CED6\" stroke-width=\"5\" fill=\"none\"/>");
                    sb.Append(Circle(120, 56, 26, "#DDEFF2", extra: "opacity=\".8\"")).Append("<circle cx=\"120\" cy=\"56\" r=\"26\" fill=\"none\" stroke=\"#1A1C20\" stroke-width=\"4\"/>");
                    sb.Append("<path d=\"M52 34 l-10 -10 M188 34 l10 -10\" stroke=\"#E5383B\" stroke-width=\"6\"/>");
                    return;
                case "mat":
                    sb.Append(Rect(20, 30, 200, 120, "#2F6BFF", rx: 6));
                    for (var i = 0; i < 6; i++) sb.Append(Rect(30 + i * 22, 40, 16, 16, "#1D4E89", rx: 3));
                    sb.Append(Rect(160, 70, 50, 70, "#1D4E89", rx: 3));
                    for (var i = 0; i < 5; i++) sb.Append($"<path d=\"M40 {80 + i * 12} H140\" stroke=\"#5B8BFF\" stroke-width=\"1\"/>");
                    return;
                case "box":
                    sb.Append(Rect(30, 30, 180, 120, "#DDEFF2", rx: 6, extra: "opacity=\".85\""));
                    for (var r = 0; r < 4; r++) for (var c = 0; c < 6; c++) sb.Append(Rect(36 + c * 29, 36 + r * 28, 26, 24, "#F4F5F0", rx: 2));
                    sb.Append(Circle(50, 50, 4, "#E5383B")).Append(Circle(80, 78, 4, "#2BB673")).Append(Rect(132, 104, 12, 4, "#5BA3D9"));
                    return;
                case "tweezers":
                    sb.Append("<path d=\"M40 160 L180 30 M60 166 L196 40\" stroke=\"#C9CED6\" stroke-width=\"8\" stroke-linecap=\"round\"/><path d=\"M40 160 L60 166\" stroke=\"#8B939D\" stroke-width=\"8\"/>");
                    return;
                case "screwdriver":
                    sb.Append("<path d=\"M30 150 L110 70\" stroke=\"#E5383B\" stroke-width=\"26\" stroke-linecap=\"round\"/><path d=\"M110 70 L196 -16\" stroke=\"#C9CED6\" stroke-width=\"6\"/>");
                    for (var i = 0; i < 6; i++) sb.Append(Rect(150 + (i % 3) * 22, 110 + (i / 3) * 26, 14, 20, "#8B939D", rx: 2));
                    return;
                case "glue":
                    sb.Append("<path d=\"M60 60 H170 V100 H110 L96 160 H70 L80 100 H60z\" fill=\"#1D4E89\"/><path d=\"M170 74 H212 V86 H170z\" fill=\"#C9CED6\"/><path d=\"M20 74 H60 V86 H20z\" fill=\"#F4F5F0\" opacity=\".85\"/>");
                    sb.Append("<g class=\"on heat\"><circle cx=\"214\" cy=\"80\" r=\"8\" fill=\"#FF7A1A\" opacity=\".5\"/></g>");
                    return;
                default: // pliers family: cutter, stripper, crimper, pump
                    if (kind == "pump")
                    {
                        sb.Append(Rect(40, 76, 150, 28, "#C9CED6", rx: 14)).Append(Rect(40, 76, 60, 28, "#2F6BFF", rx: 14)).Append(Rect(190, 84, 30, 12, "#F4F5F0", rx: 3));
                        sb.Append(Rect(10, 84, 30, 12, "#8B939D", rx: 2));
                        return;
                    }
                    var handle = kind == "stripper" ? "#F2C230" : kind == "crimper" ? "#E5383B" : "#2F6BFF";
                    sb.Append($"<path d=\"M40 160 Q80 110 110 92\" stroke=\"{handle}\" stroke-width=\"20\" stroke-linecap=\"round\" fill=\"none\"/><path d=\"M80 170 Q110 120 122 98\" stroke=\"{handle}\" stroke-width=\"20\" stroke-linecap=\"round\" fill=\"none\"/>");
                    sb.Append("<g class=\"snip\" style=\"transform-origin:116px 96px\"><path d=\"M116 96 L176 24 L188 34z\" fill=\"#8B939D\"/></g><path d=\"M116 96 L196 50 L190 62z\" fill=\"#9AA3AD\"/>");
                    sb.Append(Circle(116, 96, 7, "#5B6169"));
                    return;
            }
        }

        // ---------------- primitives ----------------

        private static string F(double v) => v.ToString("0.##", Inv);
        private static string Rect(double x, double y, double w, double h, string fill, double rx = 0, string extra = "") =>
            $"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(w)}\" height=\"{F(h)}\"{(rx > 0 ? $" rx=\"{F(rx)}\"" : "")} fill=\"{fill}\" {extra}/>";
        private static string Circle(double cx, double cy, double r, string fill, string extra = "") =>
            $"<circle cx=\"{F(cx)}\" cy=\"{F(cy)}\" r=\"{F(r)}\" fill=\"{fill}\" {extra}/>";
        private static string Text(double x, double y, string text, double size, string fill, bool bold = false) =>
            $"<text x=\"{F(x)}\" y=\"{F(y)}\" font-size=\"{F(size)}\" fill=\"{fill}\" text-anchor=\"middle\" font-family=\"IBM Plex Mono, monospace\"{(bold ? " font-weight=\"700\"" : "")}>{Enc(text)}</text>";
        private static string Mono(double x, double y, string text, double size, string fill) =>
            $"<text x=\"{F(x)}\" y=\"{F(y)}\" font-size=\"{F(size)}\" fill=\"{fill}\" font-family=\"IBM Plex Mono, monospace\">{Enc(text)}</text>";
        private static string Enc(string s) => WebUtility.HtmlEncode(s);
        private static string Short(string s, int max) => s.Length <= max ? s : s[..max];
        private static int Int(string s, int fallback) => int.TryParse(s, out var v) ? v : fallback;
        private static uint Hash(string s) { uint h = 2166136261; foreach (var ch in s) { h ^= ch; h *= 16777619; } return h; }
    }
}
