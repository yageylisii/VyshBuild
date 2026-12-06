using System.Net;
using System.Text;
using ApiGateway.UseCases.Contracts;

namespace ApiGateway.Presentation.Rendering;

internal static class BuildReportHtmlRenderer
{
    public static string RenderBuildCard(GatewaySubmissionReportDto report)
    {
        var accent = report.IsSuccess ? "#15803d" : "#b91c1c";
        var bgBadge = report.IsSuccess ? "#dcfce7" : "#fee2e2";
        var badgeText = report.IsSuccess ? "ПРОВЕРКА ПРОЙДЕНА" : "ПРОВЕРКА НЕ ПРОЙДЕНА";
        var slogan = report.IsSuccess
            ? "«Если зелёное — можно спать»"
            : "«Сборка не прошла — проверьте состав проекта»";

        var rows = new StringBuilder();
        foreach (var check in report.Checks)
        {
            var (statusLabel, color) = check.Passed
                ? ("ПРОЙДЕНО", "#15803d")
                : check.Severity.Equals("Warning", StringComparison.OrdinalIgnoreCase)
                    ? ("ПРЕДУПРЕЖДЕНИЕ", "#b45309")
                    : ("ОШИБКА", "#b91c1c");

            rows.AppendLine($"""
                <tr>
                  <td><span style="font-weight:700;color:{color};">[{E(statusLabel)}]</span></td>
                  <td><code>{E(check.RuleCode)}</code><br/><small style="color:#475569;">{E(check.RuleName)}</small></td>
                  <td>{E(check.Message)}</td>
                </tr>
                """);
        }

        return $$"""
            <!DOCTYPE html>
            <html lang="ru">
            <head>
              <meta charset="utf-8" />
              <title>ВышBuild — Отчёт {{E(report.StudentName)}} ({{E(report.AssignmentId)}})</title>
              <style>
                body { font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif; background: #f8fafc; color: #0f172a; margin: 32px; }
                .card { max-width: 820px; margin: 0 auto; background: #ffffff; border-radius: 12px; box-shadow: 0 4px 16px rgba(15, 23, 42, 0.08); overflow: hidden; border-top: 6px solid {{accent}}; }
                .header { padding: 24px 28px; border-bottom: 1px solid #e2e8f0; display: flex; justify-content: space-between; align-items: center; }
                .badge { background: {{bgBadge}}; color: {{accent}}; padding: 8px 14px; border-radius: 999px; font-weight: 700; font-size: 14px; }
                .meta { display: grid; grid-template-columns: repeat(2, 1fr); gap: 12px 24px; padding: 20px 28px; background: #f8fafc; border-bottom: 1px solid #e2e8f0; font-size: 14px; }
                .summary { padding: 18px 28px; font-size: 15px; border-bottom: 1px solid #e2e8f0; }
                table { width: 100%; border-collapse: collapse; font-size: 14px; }
                th, td { text-align: left; padding: 12px 20px; border-bottom: 1px solid #f1f5f9; vertical-align: top; }
                th { background: #f8fafc; color: #475569; font-weight: 600; }
                .footer { padding: 16px 28px; font-size: 13px; color: #64748b; display: flex; justify-content: space-between; }
                a { color: #0284c7; text-decoration: none; }
                a:hover { text-decoration: underline; }
              </style>
            </head>
            <body>
              <div class="card">
                <div class="header">
                  <div>
                    <h1 style="margin:0;font-size:22px;">ВышBuild — Карточка билда</h1>
                    <div style="color:#64748b;margin-top:4px;font-size:14px;">{{slogan}}</div>
                  </div>
                  <div class="badge">{{badgeText}}</div>
                </div>
                <div class="meta">
                  <div><strong>Студент:</strong> {{E(report.StudentName)}}</div>
                  <div><strong>Задание:</strong> {{E(report.AssignmentId)}} (попытка #{{report.AttemptNumber}})</div>
                  <div><strong>Файл:</strong> {{E(report.FileName)}} ({{report.FileSizeBytes}} байт)</div>
                  <div><strong>Тип проекта:</strong> {{E(report.DetectedProjectType)}}</div>
                  <div><strong>Идентификатор сдачи:</strong> <code>{{report.SubmissionId}}</code></div>
                  <div><strong>Время проверки:</strong> {{report.AnalyzedAt:yyyy-MM-dd HH:mm:ss 'UTC'}}</div>
                </div>
                <div class="summary">
                  <strong>Итог:</strong> {{E(report.Summary)}}
                </div>
                <table>
                  <thead>
                    <tr>
                      <th style="width:90px;">Статус</th>
                      <th style="width:240px;">Правило</th>
                      <th>Детали проверки</th>
                    </tr>
                  </thead>
                  <tbody>
                    {{rows}}
                  </tbody>
                </table>
                <div class="footer">
                  <a href="/assignments/{{Uri.EscapeDataString(report.AssignmentId)}}/dashboard">&larr; Сводка по заданию {{E(report.AssignmentId)}}</a>
                  <a href="/files/{{report.ArtifactId}}/download">Скачать исходный артефакт</a>
                </div>
              </div>
            </body>
            </html>
            """;
    }

    public static string RenderAssignmentDashboard(GatewayAssignmentReportsDto summary)
    {
        var rows = new StringBuilder();
        foreach (var item in summary.Reports)
        {
            var color = item.IsSuccess ? "#15803d" : "#b91c1c";
            var bg = item.IsSuccess ? "#dcfce7" : "#fee2e2";
            var label = item.IsSuccess ? "ПРОЙДЕНО" : "НЕ ПРОЙДЕНО";

            rows.AppendLine($"""
                <tr>
                  <td><span style="background:{bg};color:{color};padding:4px 10px;border-radius:999px;font-weight:700;font-size:12px;">{label}</span></td>
                  <td><strong>{E(item.StudentName)}</strong></td>
                  <td>#{item.AttemptNumber}</td>
                  <td>{E(item.FileName)} <small style="color:#64748b;">({item.FileSizeBytes} байт)</small></td>
                  <td>{E(item.DetectedProjectType)}</td>
                  <td>{E(item.Summary)}</td>
                  <td><a href="/reports/{item.ReportId}/card">Карточка</a> | <a href="/files/{item.ArtifactId}/download">Файл</a></td>
                </tr>
                """);
        }

        if (summary.Reports.Count == 0)
        {
            rows.AppendLine("""<tr><td colspan="7" style="text-align:center;color:#64748b;padding:24px;">Сдач по данному заданию пока нет.</td></tr>""");
        }

        return $$"""
            <!DOCTYPE html>
            <html lang="ru">
            <head>
              <meta charset="utf-8" />
              <title>ВышBuild — Сводка по заданию {{E(summary.AssignmentId)}}</title>
              <style>
                body { font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif; background: #f8fafc; color: #0f172a; margin: 32px; }
                .container { max-width: 1080px; margin: 0 auto; background: #ffffff; border-radius: 12px; box-shadow: 0 4px 16px rgba(15, 23, 42, 0.08); overflow: hidden; }
                .header { padding: 24px 28px; border-bottom: 1px solid #e2e8f0; display: flex; justify-content: space-between; align-items: center; }
                .stats { display: flex; gap: 20px; padding: 16px 28px; background: #f8fafc; border-bottom: 1px solid #e2e8f0; font-size: 14px; }
                table { width: 100%; border-collapse: collapse; font-size: 14px; }
                th, td { text-align: left; padding: 12px 16px; border-bottom: 1px solid #f1f5f9; vertical-align: middle; }
                th { background: #f8fafc; color: #475569; font-weight: 600; }
                a { color: #0284c7; text-decoration: none; }
                a:hover { text-decoration: underline; }
              </style>
            </head>
            <body>
              <div class="container">
                <div class="header">
                  <div>
                    <h1 style="margin:0;font-size:22px;">ВышBuild — Сводка преподавателя: {{E(summary.AssignmentId)}}</h1>
                  </div>
                  <div style="font-size:14px;">
                    <a href="/assignments/{{Uri.EscapeDataString(summary.AssignmentId)}}/dashboard?latestOnly=true">Только последние попытки</a> |
                    <a href="/assignments/{{Uri.EscapeDataString(summary.AssignmentId)}}/dashboard?latestOnly=false">Все попытки</a>
                  </div>
                </div>
                <div class="stats">
                  <div><strong>Всего сдач:</strong> {{summary.TotalSubmissions}}</div>
                  <div><strong>Студентов:</strong> {{summary.UniqueStudents}}</div>
                  <div style="color:#15803d;"><strong>Зелёных билдов:</strong> {{summary.PassedBuilds}}</div>
                  <div style="color:#b91c1c;"><strong>Красных билдов:</strong> {{summary.FailedBuilds}}</div>
                </div>
                <table>
                  <thead>
                    <tr>
                      <th>Билд</th>
                      <th>Студент</th>
                      <th>Попытка</th>
                      <th>Артефакт</th>
                      <th>Стек</th>
                      <th>Вердикт</th>
                      <th>Действия</th>
                    </tr>
                  </thead>
                  <tbody>
                    {{rows}}
                  </tbody>
                </table>
              </div>
            </body>
            </html>
            """;
    }

    private static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
