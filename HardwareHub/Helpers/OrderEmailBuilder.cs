using System.Net;
using System.Text;
using HardwareHub.Models;
using HardwareHub.Models.Enums;

namespace HardwareHub.Helpers
{
    public static class OrderEmailBuilder
    {
        private const string Brand = "#14213D";
        private const string Accent = "#D9A441";
        private const string Muted = "#64748b";
        private const string Border = "#e2e8f0";

        // ---------- Customer confirmation (Arabic or English) ----------
        public static (string Subject, string Body) BuildCustomerEmail(Order order, string? trackUrl = null)
        {
            var ar = order.Language == "ar";

            var subject = ar
                ? $"تأكيد طلبك رقم {order.OrderNumber}"
                : $"Order confirmation {order.OrderNumber}";

            var sb = new StringBuilder();

            sb.Append($"<h1 style='margin:0 0 8px;font-size:24px;color:{Brand}'>" +
                      $"{(ar ? "شكرًا لطلبك! 🎉" : "Thank you for your order! 🎉")}</h1>");
            sb.Append($"<p style='margin:0 0 24px;font-size:15px;line-height:1.6;color:{Muted}'>" +
                      $"{(ar ? "أهلًا" : "Hi")} {Enc(order.CustomerName)}, " +
                      $"{(ar ? "استلمنا طلبك وسنتواصل معك قريبًا لتأكيد التوصيل." : "we received your order and will contact you soon to confirm delivery.")}</p>");

            sb.Append(OrderBadge(order, ar));
            sb.Append(TrackButton(trackUrl, ar));
            sb.Append(ItemsTable(order, ar));
            sb.Append(TotalBox(order, ar));

            sb.Append(InfoCard(ar ? "عنوان التوصيل" : "Delivery address",
                $"{Enc(order.Address)}, {Enc(order.City)}<br/>{Enc(order.Phone)}"));
            sb.Append(InfoCard(ar ? "طريقة الدفع" : "Payment method",
                ar ? "الدفع عند الاستلام" : "Cash on delivery"));

            var footer = ar
                ? "لو عندك أي استفسار، رد على هذا الإيميل وسنساعدك."
                : "Questions? Just reply to this email and we'll help.";

            return (subject, Layout(ar, subject, sb.ToString(), footer));
        }

        // ---------- New-order alert for the store owner (always English) ----------
        public static (string Subject, string Body) BuildAdminEmail(Order order)
        {
            var subject = $"New order {order.OrderNumber} - {order.TotalPrice.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} EGP";

            var sb = new StringBuilder();
            sb.Append($"<h1 style='margin:0 0 16px;font-size:24px;color:{Brand}'>New order received 🛒</h1>");
            sb.Append(OrderBadge(order, false));

            sb.Append(InfoCard("Customer",
                $"<strong>{Enc(order.CustomerName)}</strong><br/>" +
                $"{Enc(order.CustomerEmail)}<br/>{Enc(order.Phone)}"));
            sb.Append(InfoCard("Delivery address", $"{Enc(order.Address)}, {Enc(order.City)}"));

            if (!string.IsNullOrWhiteSpace(order.Notes))
                sb.Append(InfoCard("Customer notes", Enc(order.Notes)));

            sb.Append(ItemsTable(order, false));
            sb.Append(TotalBox(order, false));
            sb.Append(InfoCard("Payment", "Cash on delivery"));

            return (subject, Layout(false, subject, sb.ToString(), "HardwareHub order notification"));
        }

        // ---------- Status update for the customer (in the order's language) ----------
        public static (string Subject, string Body) BuildStatusEmail(Order order, string? note = null, string? trackUrl = null)
        {
            var ar = order.Language == "ar";
            var status = Lang.StatusText(order.Status, ar);

            var subject = ar
                ? $"تحديث طلبك {order.OrderNumber}: {status}"
                : $"Your order {order.OrderNumber} is {status.ToLowerInvariant()}";

            var message = order.Status switch
            {
                OrderStatus.Confirmed => ar ? "أكدنا طلبك وبنجهز القطع دلوقتي." : "We confirmed your order and are packing your parts now.",
                OrderStatus.Shipped => ar ? "طلبك خرج للشحن وهيوصلك قريب. جهّز المبلغ للدفع عند الاستلام." : "Your order is on its way. Please have the cash ready on delivery.",
                OrderStatus.Delivered => ar ? "تم توصيل طلبك. نتمنى تستمتع بالبناء!" : "Your order was delivered. Happy building!",
                OrderStatus.Cancelled => ar ? "تم إلغاء طلبك. لو ده حصل بالغلط، رد على الإيميل ده." : "Your order was cancelled. If this is a mistake, reply to this email.",
                _ => ar ? "حالة طلبك اتغيرت." : "Your order status changed."
            };

            var sb = new StringBuilder();
            sb.Append($"<h1 style='margin:0 0 8px;font-size:24px;color:{Brand}'>{Enc(status)}</h1>");
            sb.Append($"<p style='margin:0 0 24px;font-size:15px;line-height:1.6;color:{Muted}'>" +
                      $"{(ar ? "أهلًا" : "Hi")} {Enc(order.CustomerName)}, {Enc(message)}</p>");
            sb.Append(OrderBadge(order, ar));
            sb.Append(StatusTrack(order.Status, ar));

            if (order.Status == OrderStatus.Shipped && (!string.IsNullOrWhiteSpace(order.Courier) || !string.IsNullOrWhiteSpace(order.TrackingNumber)))
            {
                var lines = new List<string>();
                if (!string.IsNullOrWhiteSpace(order.Courier)) lines.Add($"{(ar ? "شركة الشحن" : "Courier")}: <strong>{Enc(order.Courier)}</strong>");
                if (!string.IsNullOrWhiteSpace(order.TrackingNumber)) lines.Add($"{(ar ? "رقم الشحنة" : "Tracking number")}: <strong style='font-family:Consolas,monospace'>{Enc(order.TrackingNumber)}</strong>");
                sb.Append(InfoCard(ar ? "بيانات الشحن" : "Shipping details", string.Join("<br/>", lines)));
            }
            if (!string.IsNullOrWhiteSpace(note))
                sb.Append(InfoCard(ar ? "ملاحظة من المتجر" : "Note from the store", Enc(note)));

            sb.Append(TrackButton(trackUrl, ar));
            sb.Append(ItemsTable(order, ar));
            sb.Append(TotalBox(order, ar));

            var footer = ar
                ? "لو عندك أي استفسار، رد على هذا الإيميل وسنساعدك."
                : "Questions? Just reply to this email and we'll help.";

            return (subject, Layout(ar, subject, sb.ToString(), footer));
        }

        private static string TrackButton(string? url, bool ar)
        {
            if (string.IsNullOrWhiteSpace(url)) return string.Empty;
            return $@"<table role=""presentation"" cellpadding=""0"" cellspacing=""0"" style=""margin:0 0 24px""><tr>
<td style=""background:{Accent};border-radius:6px""><a href=""{Enc(url)}"" style=""display:inline-block;padding:12px 22px;font-size:15px;font-weight:700;color:{Brand};text-decoration:none"">{(ar ? "تتبع طلبك" : "Track your order")}</a></td>
</tr></table>";
        }

        private static string StatusTrack(OrderStatus current, bool ar)
        {
            if (current == OrderStatus.Cancelled) return string.Empty;
            var steps = new[] { OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Shipped, OrderStatus.Delivered };
            var sb = new StringBuilder("<table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='margin-bottom:24px'><tr>");
            foreach (var step in steps)
            {
                var done = step <= current;
                sb.Append($"<td style='padding:0 2px'><div style='height:6px;border-radius:3px;background:{(done ? Accent : Border)}'></div>" +
                          $"<div style='font-size:11px;padding-top:6px;text-align:center;color:{(done ? Brand : Muted)};font-weight:{(step == current ? 700 : 400)}'>{Enc(Lang.StatusText(step, ar))}</div></td>");
            }
            sb.Append("</tr></table>");
            return sb.ToString();
        }

        // ---------- building blocks ----------
        private static string Layout(bool ar, string preheader, string inner, string footer)
        {
            var dir = ar ? "rtl" : "ltr";
            var align = ar ? "right" : "left";

            return $@"<!DOCTYPE html>
<html dir=""{dir}""><head><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width,initial-scale=1""></head>
<body style=""margin:0;padding:0;background:#f4f6f8"">
<div style=""display:none;max-height:0;overflow:hidden;opacity:0"">{Enc(preheader)}</div>
<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background:#f4f6f8;padding:24px 12px"">
<tr><td align=""center"">
<table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;background:#ffffff;border-radius:12px;overflow:hidden;font-family:'Segoe UI',Tahoma,Arial,sans-serif;color:#1e293b;text-align:{align}"">
<tr><td style=""background:{Brand};padding:22px 32px"">
<span style=""font-size:22px;font-weight:700;color:#ffffff"">Hardware<span style=""color:{Accent}"">Hub</span></span>
</td></tr>
<tr><td style=""padding:32px"">{inner}</td></tr>
<tr><td style=""background:#f8fafc;padding:20px 32px;font-size:12px;color:{Muted};text-align:center"">{Enc(footer)}</td></tr>
</table>
</td></tr></table>
</body></html>";
        }

        private static string OrderBadge(Order order, bool ar)
        {
            return $@"<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:24px""><tr>
<td style=""background:#ecfeff;border:1px solid #a5f3fc;border-radius:8px;padding:14px 16px"">
<div style=""font-size:12px;color:{Muted}"">{(ar ? "رقم الطلب" : "Order number")}</div>
<div style=""font-size:18px;font-weight:700;color:{Brand};letter-spacing:.5px"">{order.OrderNumber}</div>
<div style=""font-size:12px;color:{Muted};margin-top:2px"">{order.CreatedAt:yyyy-MM-dd HH:mm} UTC</div>
</td></tr></table>";
        }

        private static string ItemsTable(Order order, bool ar)
        {
            var align = ar ? "right" : "left";
            var sb = new StringBuilder();

            sb.Append($"<table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='border-collapse:collapse;margin-bottom:8px'>");
            sb.Append($"<tr>" +
                      $"<th style='padding:10px 8px;text-align:{align};font-size:12px;color:{Muted};border-bottom:2px solid {Border}'>{(ar ? "المنتج" : "Product")}</th>" +
                      $"<th style='padding:10px 8px;text-align:center;font-size:12px;color:{Muted};border-bottom:2px solid {Border}'>{(ar ? "الكمية" : "Qty")}</th>" +
                      $"<th style='padding:10px 8px;text-align:center;font-size:12px;color:{Muted};border-bottom:2px solid {Border}'>{(ar ? "المجموع" : "Subtotal")}</th></tr>");

            var i = 0;
            foreach (var item in order.Items)
            {
                var bg = i++ % 2 == 0 ? "#ffffff" : "#f8fafc";
                var name = ar ? item.ProductNameAr : item.ProductNameEn;

                sb.Append($"<tr style='background:{bg}'>" +
                          $"<td style='padding:12px 8px;text-align:{align};font-size:14px;border-bottom:1px solid {Border}'>" +
                          $"{Enc(name)}<div style='font-size:12px;color:{Muted}'>{Enc(item.Sku)} · {item.UnitPrice:N2}</div></td>" +
                          $"<td style='padding:12px 8px;text-align:center;font-size:14px;border-bottom:1px solid {Border}'>{item.Quantity}</td>" +
                          $"<td style='padding:12px 8px;text-align:center;font-size:14px;font-weight:600;border-bottom:1px solid {Border}'>{item.Quantity * item.UnitPrice:N2}</td></tr>");
            }

            sb.Append("</table>");
            return sb.ToString();
        }

        private static string TotalBox(Order order, bool ar)
        {
            return $@"<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin:8px 0 24px""><tr>
<td style=""background:{Brand};border-radius:8px;padding:16px 20px;color:#ffffff;font-size:15px"">{(ar ? "الإجمالي" : "Total")}</td>
<td style=""background:{Brand};border-radius:8px;padding:16px 20px;color:{Accent};font-size:20px;font-weight:700;text-align:{(ar ? "left" : "right")}"">{order.TotalPrice.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} EGP</td>
</tr></table>";
        }

        private static string InfoCard(string title, string htmlContent)
        {
            return $@"<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:12px""><tr>
<td style=""border:1px solid {Border};border-radius:8px;padding:14px 16px;font-size:14px;line-height:1.6"">
<div style=""font-size:12px;color:{Muted};margin-bottom:4px"">{Enc(title)}</div>{htmlContent}
</td></tr></table>";
        }

        // Encodes customer-typed text so it can never inject HTML into the email
        private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
    }
}