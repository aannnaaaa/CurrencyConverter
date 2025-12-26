using CurrencyConverter.ViewModels;

namespace CurrencyConverter.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    private void OnDateSelected(object sender, DateChangedEventArgs e)
    {
        _ = _viewModel.LoadExchangeRatesAsync();
    }
}