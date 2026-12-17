using Microsoft.Data.SqlClient;

namespace HardwareHub.Helpers
{
    // Catches the usual deployment mistakes before the app tries to start properly,
    // so the server shows a plain checklist instead of a bare "500.30" error.
    // Never prints secrets: only which setting is missing or wrong.
    public static class SetupCheck
    {
        public static List<string> Problems(WebApplicationBuilder builder)
        {
            var problems = new List<string>();
            if (builder.Environment.IsDevelopment()) return problems;

            var cfg = builder.Configuration;
            var prodFile = Path.Combine(builder.Environment.ContentRootPath, "appsettings.Production.json");
            if (!File.Exists(prodFile))
            {
                problems.Add("appsettings.Production.json is missing. Create it next to HardwareHub.dll (copy appsettings.Production.json.example) and fill in the values.");
                return problems;
            }

            var cs = cfg.GetConnectionString("conString") ?? "";
            if (cs.Length == 0 || cs.Contains("REPLACE") || cs.Contains("SQLEXPRESS", StringComparison.OrdinalIgnoreCase) || cs.Contains("Trusted_Connection", StringComparison.OrdinalIgnoreCase))
                problems.Add("ConnectionStrings:conString still points at a placeholder or a local database. Paste the MonsterASP MS SQL connection string.");
            else
            {
                try { _ = new SqlConnectionStringBuilder(cs); }
                catch { problems.Add("ConnectionStrings:conString is not a valid SQL Server connection string."); }
            }

            if (string.IsNullOrWhiteSpace(cfg["Seed:AdminPassword"]) || cfg["Seed:AdminPassword"]!.StartsWith("REPLACE"))
                problems.Add("Seed:AdminPassword is not set, so no admin account can be created.");

            var smtpPass = cfg["Email:SmtpPassword"] ?? "";
            if (smtpPass.Length == 0 || smtpPass.StartsWith("REPLACE"))
                problems.Add("Email:SmtpPassword is not set. The shop works, but no order emails will be sent. (Warning only.)");

            var hosts = cfg["AllowedHosts"] ?? "*";
            if (hosts.Contains("REPLACE"))
                problems.Add("AllowedHosts still has a placeholder. Put your site address, e.g. hardwarehub.runasp.net.");

            return problems;
        }

        public static bool IsBlocking(string problem) => !problem.Contains("(Warning only.)");

        public static string Page(IEnumerable<string> problems, string? extra = null)
        {
            var items = string.Join("", problems.Select(p => $"<li>{System.Net.WebUtility.HtmlEncode(p)}</li>"));
            var more = extra == null ? "" : $"<p><strong>Details:</strong> {System.Net.WebUtility.HtmlEncode(extra)}</p>";
            return $@"<!doctype html><html><head><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width,initial-scale=1""><title>HardwareHub setup</title>
<style>body{{font:16px/1.6 system-ui,sans-serif;background:#EEF0E8;color:#14213D;max-width:720px;margin:3rem auto;padding:0 1rem}}h1{{font-size:1.6rem}}li{{margin:.5rem 0}}code{{background:#fff;padding:.1rem .3rem}}</style></head>
<body><h1>HardwareHub needs one more setup step</h1><p>The site is uploaded, but its server settings need fixing:</p><ul>{items}</ul>{more}
<p>Edit <code>appsettings.Production.json</code> in the MonsterASP File Manager, then restart the website.</p></body></html>";
        }
    }
}
