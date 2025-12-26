using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CurrencyConverter.Models;
using CurrencyConverter.Services;
using System.Globalization;

namespace CurrencyConverter.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly ICurrencyService _currencyService;

    private DateTime _selectedDate;
    private DateTime _actualDate;
    private List<Currency> _currencies;
    private Currency _fromCurrency;
    private Currency _toCurrency;
    private string _fromAmount;
    private string _toAmount;
    private string _rateInfo;
    private string _exchangeRateInfo;

    public event PropertyChangedEventHandler PropertyChanged;

    public MainViewModel(ICurrencyService currencyService)
    {
        _currencyService = currencyService;

        MinimumDate = new DateTime(2000, 1, 1);
        MaximumDate = DateTime.Now;

        LoadSettings();

        LoadExchangeRatesCommand = new Command(async () => await LoadExchangeRatesAsync());

        _ = LoadExchangeRatesAsync();
    }

    public DateTime MinimumDate { get; }
    public DateTime MaximumDate { get; }

    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (_selectedDate != value)
            {
                _selectedDate = value.Date;
                if (_selectedDate > MaximumDate)
                {
                    _selectedDate = MaximumDate;
                }
                if (_selectedDate < MinimumDate)
                {
                    _selectedDate = MinimumDate;
                }
                OnPropertyChanged();
                SaveSettings();
            }
        }
    }

    public DateTime ActualDate
    {
        get => _actualDate;
        set
        {
            _actualDate = value;
            OnPropertyChanged();
        }
    }

    public List<Currency> Currencies
    {
        get => _currencies;
        set
        {
            _currencies = value;
            OnPropertyChanged();
        }
    }

    public Currency FromCurrency
    {
        get => _fromCurrency;
        set
        {
            if (_fromCurrency != value)
            {
                _fromCurrency = value;
                OnPropertyChanged();
                CalculateConversion();
                SaveSettings();
            }
        }
    }

    public Currency ToCurrency
    {
        get => _toCurrency;
        set
        {
            if (_toCurrency != value)
            {
                _toCurrency = value;
                OnPropertyChanged();
                CalculateConversion();
                SaveSettings();
            }
        }
    }

    public string FromAmount
    {
        get => _fromAmount;
        set
        {
            if (_fromAmount != value)
            {
                _fromAmount = value;
                OnPropertyChanged();
                CalculateConversion();
                SaveSettings();
            }
        }
    }

    public string ToAmount
    {
        get => _toAmount;
        set
        {
            _toAmount = value;
            OnPropertyChanged();
        }
    }

    public string RateInfo
    {
        get => _rateInfo;
        set
        {
            _rateInfo = value;
            OnPropertyChanged();
        }
    }

    public string ExchangeRateInfo
    {
        get => _exchangeRateInfo;
        set
        {
            _exchangeRateInfo = value;
            OnPropertyChanged();
        }
    }

    public ICommand LoadExchangeRatesCommand { get; }

    public async Task LoadExchangeRatesAsync()
    {
        try
        {
            ExchangeRateInfo = "";
            var (rates, actualDate) = await _currencyService.GetExchangeRatesAsync(SelectedDate);
            Currencies = rates;
            ActualDate = actualDate;

            UpdateRateInfo();
            RestoreSelectedCurrencies();
            CalculateConversion();
        }
        catch (Exception ex)
        {
            Currencies = new List<Currency>();
            ExchangeRateInfo = $"Ошибка загрузки: {ex.Message}";
            RateInfo = $"Курс на {SelectedDate:dd MMMM yyyy} (данные недоступны)";
        }
    }

    private void CalculateConversion()
    {
        if (FromCurrency == null || ToCurrency == null ||
            string.IsNullOrWhiteSpace(FromAmount) || Currencies == null || Currencies.Count == 0)
        {
            ToAmount = "";
            ExchangeRateInfo = "";
            return;
        }

        if (!double.TryParse(FromAmount.Replace(',', '.'),
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out double amount))
        {
            ToAmount = "";
            return;
        }

        var fromRate = FromCurrency.RatePerUnit;
        var toRate = ToCurrency.RatePerUnit;

        var amountInRub = amount * fromRate;
        var result = amountInRub / toRate;

        ToAmount = result.ToString("F2", CultureInfo.InvariantCulture);

        var exchangeRate = fromRate / toRate;
        ExchangeRateInfo = $"1 {FromCurrency.Code} = {exchangeRate:F4} {ToCurrency.Code}";
    }

    private void UpdateRateInfo()
    {
        var culture = new CultureInfo("ru-RU");
        var info = $"Курс на {ActualDate.ToString("dd MMMM yyyy", culture)}";
        if (ActualDate.Date != SelectedDate.Date)
        {
            info += " (ближайшая доступная дата)";
        }
        RateInfo = info;
    }

    private void RestoreSelectedCurrencies()
    {
        if (Currencies == null || Currencies.Count == 0)
            return;

        var fromCode = Preferences.Get("FromCurrencyCode", "RUB");
        var toCode = Preferences.Get("ToCurrencyCode", "BGN");

        FromCurrency = Currencies.FirstOrDefault(c => c.Code == fromCode) ?? Currencies[0];
        ToCurrency = Currencies.FirstOrDefault(c => c.Code == toCode) ??
                     (Currencies.Count > 1 ? Currencies[1] : Currencies[0]);
    }

    private void LoadSettings()
    {
        var dateStr = Preferences.Get("SelectedDate", DateTime.Now.ToString("o"));
        if (DateTime.TryParse(dateStr, out DateTime savedDate))
        {
            _selectedDate = savedDate;
            if (_selectedDate > MaximumDate)
            {
                _selectedDate = MaximumDate;
            }
            if (_selectedDate < MinimumDate)
            {
                _selectedDate = MinimumDate;
            }
        }
        else
        {
            _selectedDate = DateTime.Now;
        }

        _fromAmount = Preferences.Get("FromAmount", "1");
    }

    private void SaveSettings()
    {
        Preferences.Set("SelectedDate", SelectedDate.ToString("o"));
        Preferences.Set("FromAmount", FromAmount ?? "1");

        if (FromCurrency != null)
            Preferences.Set("FromCurrencyCode", FromCurrency.Code);

        if (ToCurrency != null)
            Preferences.Set("ToCurrencyCode", ToCurrency.Code);
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}