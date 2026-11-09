using System.Globalization;
using System.Net;

namespace WebApplication_lab1
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var app = builder.Build();

            app.MapGet("/", () =>
                Results.Content(Page(Guid.NewGuid().ToString()), "text/html; charset=utf-8"));

            app.MapPost("/", async (HttpContext context) =>
            {
                var form = await context.Request.ReadFormAsync();

                var guid = form["guid"].ToString();
                if (string.IsNullOrWhiteSpace(guid))
                {
                    guid = Guid.NewGuid().ToString();
                }

                var a = form["a"].ToString();
                var b = form["b"].ToString();
                var op = form["op"].ToString();

                string? error = null;
                double? result = null;

                if (!double.TryParse(a, NumberStyles.Any, CultureInfo.InvariantCulture, out var x) ||
                    !double.TryParse(b, NumberStyles.Any, CultureInfo.InvariantCulture, out var y))
                {
                    error = "Введите оба числа.";
                }
                else
                {
                    switch (op)
                    {
                        case "+": result = x + y; break;
                        case "-": result = x - y; break;
                        case "*": result = x * y; break;
                        case "/" when y != 0: result = x / y; break;
                        case "/": error = "Деление на ноль невозможно."; break;
                        default: error = "Неизвестная операция."; break;
                    }
                }

                return Results.Content(Page(guid, a, b, op, result, error), "text/html; charset=utf-8");
            });

            app.Run();
        }

        private static string Page(string guid, string a = "", string b = "", string op = "+",
            double? result = null, string? error = null)
        {
            var message = error is not null
                ? $"<p class=\"error\">{WebUtility.HtmlEncode(error)}</p>"
                : result is not null
                    ? $"<p class=\"result\">{WebUtility.HtmlEncode(a)} {WebUtility.HtmlEncode(op)} {WebUtility.HtmlEncode(b)} = <strong>{result.Value.ToString(CultureInfo.InvariantCulture)}</strong></p>"
                    : "";

            return $@"<!DOCTYPE html>
<html lang=""ru"">
<head>
    <meta charset=""utf-8"">
    <title>Калькулятор</title>
    <style>
        body {{ font-family: system-ui, sans-serif; max-width: 32rem; margin: 2rem auto; padding: 0 1rem; }}
        input, select, button {{ font: inherit; padding: .4rem .5rem; }}
        input {{ width: 10rem; }}
        code {{ background: #f2f2f2; padding: .1rem .3rem; }}
    </style>
</head>
<body>
    <h1>Калькулятор</h1>
    <form method=""post"" action=""/"">
        <input type=""hidden"" name=""guid"" value=""{guid}"">
        <p><input type=""number"" step=""any"" name=""a"" value=""{WebUtility.HtmlEncode(a)}"" placeholder=""Первое число""></p>
        <p>
            <select name=""op"">
                <option value=""+""{(op == "+" ? " selected" : "")}>+ сложение</option>
                <option value=""-""{(op == "-" ? " selected" : "")}>&minus; вычитание</option>
                <option value=""*""{(op == "*" ? " selected" : "")}>&times; умножение</option>
                <option value=""/""{(op == "/" ? " selected" : "")}>&divide; деление</option>
            </select>
        </p>
        <p><input type=""number"" step=""any"" name=""b"" value=""{WebUtility.HtmlEncode(b)}"" placeholder=""Второе число""></p>
        <button type=""submit"">Вычислить</button>
    </form>
    {message}
    <p>GUID операции: <code>{guid}</code></p>
</body>
</html>";
        }
    }
}
