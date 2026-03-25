using System.Globalization;
using System.Text;
using MetrumCopilotChartSkill.Models;

namespace MetrumCopilotChartSkill.Services;

public sealed class SvgChartRenderer
{
    public string Render(ChartResponse response)
        => response.ChartType.Equals("line", StringComparison.OrdinalIgnoreCase)
            ? RenderLineChart(response)
            : RenderHorizontalBarChart(response);

    private static string RenderHorizontalBarChart(ChartResponse response)
    {
        var points = response.Points.Take(12).ToList();
        const int width = 1200;
        var height = Math.Max(360, 140 + points.Count * 54);
        const int left = 260;
        const int right = 60;
        const int top = 100;
        const int rowHeight = 42;
        const int barHeight = 24;
        var chartWidth = width - left - right;
        var max = points.Count == 0 ? 1m : Math.Max(1m, points.Max(p => p.Value));

        var sb = new StringBuilder();
        sb.AppendLine($"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}' viewBox='0 0 {width} {height}'>");
        sb.AppendLine("<rect width='100%' height='100%' fill='#ffffff'/>");
        sb.AppendLine($"<text x='40' y='42' font-size='28' font-family='Segoe UI, Arial' font-weight='700' fill='#111827'>{Escape(response.Title)}</text>");
        sb.AppendLine($"<text x='40' y='72' font-size='16' font-family='Segoe UI, Arial' fill='#4b5563'>{Escape(response.Subtitle)}</text>");

        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var y = top + i * rowHeight;
            var barWidth = max == 0 ? 0 : (double)(point.Value / max) * chartWidth;
            sb.AppendLine($"<text x='{left - 10}' y='{y + 18}' text-anchor='end' font-size='15' font-family='Segoe UI, Arial' fill='#111827'>{Escape(point.Label)}</text>");
            sb.AppendLine($"<rect x='{left}' y='{y}' rx='6' ry='6' width='{chartWidth}' height='{barHeight}' fill='#eef2ff'/>");
            sb.AppendLine($"<rect x='{left}' y='{y}' rx='6' ry='6' width='{barWidth.ToString("0.##", CultureInfo.InvariantCulture)}' height='{barHeight}' fill='#2563eb'/>");
            sb.AppendLine($"<text x='{left + Math.Min(chartWidth - 4, barWidth + 8)}' y='{y + 18}' font-size='14' font-family='Segoe UI, Arial' fill='#111827'>{FormatNumber(point.Value)}</text>");
        }

        sb.AppendLine($"<text x='40' y='{height - 22}' font-size='14' font-family='Segoe UI, Arial' fill='#6b7280'>Grandeza: {Escape(response.QuantityName)} | QuantityID: {response.QuantityId}</text>");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string RenderLineChart(ChartResponse response)
    {
        var points = response.Points.Take(200).ToList();
        const int width = 1200;
        const int height = 520;
        const int left = 80;
        const int right = 40;
        const int top = 100;
        const int bottom = 60;
        var chartWidth = width - left - right;
        var chartHeight = height - top - bottom;
        var max = points.Count == 0 ? 1m : points.Max(p => p.Value);
        var min = points.Count == 0 ? 0m : points.Min(p => p.Value);
        if (max == min) max = min + 1;

        var sb = new StringBuilder();
        sb.AppendLine($"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}' viewBox='0 0 {width} {height}'>");
        sb.AppendLine("<rect width='100%' height='100%' fill='#ffffff'/>");
        sb.AppendLine($"<text x='40' y='42' font-size='28' font-family='Segoe UI, Arial' font-weight='700' fill='#111827'>{Escape(response.Title)}</text>");
        sb.AppendLine($"<text x='40' y='72' font-size='16' font-family='Segoe UI, Arial' fill='#4b5563'>{Escape(response.Subtitle)}</text>");
        sb.AppendLine($"<line x1='{left}' y1='{top + chartHeight}' x2='{left + chartWidth}' y2='{top + chartHeight}' stroke='#9ca3af' stroke-width='1'/>");
        sb.AppendLine($"<line x1='{left}' y1='{top}' x2='{left}' y2='{top + chartHeight}' stroke='#9ca3af' stroke-width='1'/>");

        for (var i = 0; i <= 4; i++)
        {
            var y = top + chartHeight - (chartHeight / 4.0) * i;
            var val = min + ((max - min) / 4m) * i;
            sb.AppendLine($"<line x1='{left}' y1='{y.ToString("0.##", CultureInfo.InvariantCulture)}' x2='{left + chartWidth}' y2='{y.ToString("0.##", CultureInfo.InvariantCulture)}' stroke='#e5e7eb' stroke-width='1'/>");
            sb.AppendLine($"<text x='{left - 10}' y='{(y + 4).ToString("0.##", CultureInfo.InvariantCulture)}' text-anchor='end' font-size='12' font-family='Segoe UI, Arial' fill='#6b7280'>{FormatNumber(val)}</text>");
        }

        if (points.Count > 0)
        {
            var coords = new List<string>();
            for (var i = 0; i < points.Count; i++)
            {
                var x = left + (points.Count == 1 ? chartWidth / 2.0 : (chartWidth * i / (double)(points.Count - 1)));
                var ratio = (double)((points[i].Value - min) / (max - min));
                var y = top + chartHeight - ratio * chartHeight;
                coords.Add($"{x.ToString("0.##", CultureInfo.InvariantCulture)},{y.ToString("0.##", CultureInfo.InvariantCulture)}");
            }
            sb.AppendLine($"<polyline fill='none' stroke='#2563eb' stroke-width='3' points='{string.Join(" ", coords)}'/>");

            for (var i = 0; i < points.Count; i += Math.Max(1, points.Count / 8))
            {
                var x = left + (points.Count == 1 ? chartWidth / 2.0 : (chartWidth * i / (double)(points.Count - 1)));
                var ratio = (double)((points[i].Value - min) / (max - min));
                var y = top + chartHeight - ratio * chartHeight;
                sb.AppendLine($"<circle cx='{x.ToString("0.##", CultureInfo.InvariantCulture)}' cy='{y.ToString("0.##", CultureInfo.InvariantCulture)}' r='4' fill='#1d4ed8'/>");
                sb.AppendLine($"<text x='{x.ToString("0.##", CultureInfo.InvariantCulture)}' y='{height - 22}' text-anchor='middle' font-size='11' font-family='Segoe UI, Arial' fill='#6b7280'>{Escape(ShortLabel(points[i].Label))}</text>");
            }
        }

        sb.AppendLine($"<text x='40' y='{height - 22}' font-size='14' font-family='Segoe UI, Arial' fill='#6b7280'>Grandeza: {Escape(response.QuantityName)} | QuantityID: {response.QuantityId}</text>");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string ShortLabel(string input)
    {
        if (input.Length <= 16) return input;
        return input[..16] + "…";
    }

    private static string FormatNumber(decimal value)
        => value.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"));

    private static string Escape(string? value)
        => System.Security.SecurityElement.Escape(value) ?? string.Empty;
}
