using System.Text.Json;
using CurrencyConverter.Models;

namespace CurrencyConverter.Services;

public interface ICurrencyService
{
    Task<(List<Currency>, DateTime)> GetExchangeRatesAsync(DateTime date);
}

public class CurrencyService : ICurrencyService
{
    private readonly HttpClient _httpClient;
    private const string API_BASE = "https://www.cbr-xml-daily.ru";

    public CurrencyService()
    {
        _httpClient = new HttpClient();
    }

    public async Task<(List<Currency>, DateTime)> GetExchangeRatesAsync(DateTime date)
    {
        try
        {
            var url = date.Date == DateTime.Now.Date
                ? $"{API_BASE}/daily_json.js"
                : $"{API_BASE}/archive/{date:yyyy/MM/dd}/daily_json.js";

            var response = await _httpClient.GetStringAsync(url);
            var rates = ParseRates(response, out DateTime actualDate);
            return (rates, actualDate);
        }
        catch
        {
            return await TryLoadNearestDateAsync(date);
        }
    }

    private async Task<(List<Currency>, DateTime)> TryLoadNearestDateAsync(DateTime startDate)
    {
        for (int i = 1; i <= 10; i++)
        {  
            try
            {
                var tryDate = startDate.AddDays(-i);
                var url = $"{API_BASE}/archive/{tryDate:yyyy/MM/dd}/daily_json.js";
                var response = await _httpClient.GetStringAsync(url);
                var rates = ParseRates(response, out DateTime actualDate);
                return (rates, actualDate);
            }
            catch
            {
                continue;
            }
        }

        throw new Exception("Не удалось загрузить курсы валют");
    }

    private List<Currency> ParseRates(string json, out DateTime actualDate)
    {
        var currencies = new List<Currency>();

        currencies.Add(new Currency
        {
            Code = "RUB",
            Name = "Российский рубль",
            Value = 1,
            Nominal = 1
        });

        try
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var data = JsonSerializer.Deserialize<ExchangeRateResponse>(json, options);
            actualDate = data?.Date ?? DateTime.Now;

            if (data?.Valute != null)
            {
                foreach (var kvp in data.Valute)
                {
                    currencies.Add(new Currency
                    {
                        Code = kvp.Value.CharCode,
                        Name = kvp.Value.Name,
                        Value = kvp.Value.Value,
                        Nominal = kvp.Value.Nominal
                    });
                }
            }
        }
        catch
        {
            ParseSimple(json, currencies);
            actualDate = DateTime.Now;
        }

        return currencies.OrderBy(c => c.Code).ToList();
    }

    private void ParseSimple(string json, List<Currency> currencies)
    {
        var codes = new[] { "USD", "EUR", "GBP", "KZT", "JPY", "CNY" };

        foreach (var code in codes)
        {
            var currency = ExtractCurrency(json, code);
            if (currency != null)
                currencies.Add(currency);
        }
    }

    private Currency ExtractCurrency(string json, string code)
    {
        var index = json.IndexOf($"\"{code}\"");
        if (index == -1) return null;

        var section = json.Substring(index, Math.Min(500, json.Length - index));

        var nameStart = section.IndexOf("\"Name\":\"") + 8;
        var nameEnd = section.IndexOf("\"", nameStart);

        var valueStart = section.IndexOf("\"Value\":") + 8;
        var valueEnd = section.IndexOf(",", valueStart);

        var nominalStart = section.IndexOf("\"Nominal\":") + 10;
        var nominalEnd = section.IndexOf(",", nominalStart);

        if (nameStart > 8 && valueStart > 8 && nominalStart > 10)
        {
            try
            {
                var name = section.Substring(nameStart, nameEnd - nameStart);
                var valueStr = section.Substring(valueStart, valueEnd - valueStart).Trim();
                var nominalStr = section.Substring(nominalStart, nominalEnd - nominalStart).Trim();

                return new Currency
                {
                    Code = code,
                    Name = name,
                    Value = double.Parse(valueStr.Replace(',', '.'),
                        System.Globalization.CultureInfo.InvariantCulture),
                    Nominal = int.Parse(nominalStr)
                };
            }
            catch { }
        }

        return null;
    }
}