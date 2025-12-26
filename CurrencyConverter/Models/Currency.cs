namespace CurrencyConverter.Models;

public class Currency
{
    public string Code { get; set; }
    public string Name { get; set; }
    public double Value { get; set; }
    public int Nominal { get; set; }

    public string DisplayName => $"{Name} ({Code})";

    public double RatePerUnit => Value / Nominal;
}

public class ExchangeRateResponse
{
    public DateTime Date { get; set; }
    public Dictionary<string, CurrencyData> Valute { get; set; }
}

public class CurrencyData
{
    public string CharCode { get; set; }
    public string Name { get; set; }
    public int Nominal { get; set; }
    public double Value { get; set; }
}