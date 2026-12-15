using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using LendCore.Legacy.Data;
using LendCore.Legacy.DesktopClient;

namespace LendCore.Legacy.Desktop;

public partial class MainWindow : Window
{
    private readonly LegacyCustomerRepository _repository = new();
    private readonly LegacyDesktopApiClient _apiClient;
    private LegacyCustomer? _customer;

    public MainWindow()
    {
        InitializeComponent();
        var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        using var settings = JsonDocument.Parse(File.ReadAllText(settingsPath));
        var apiBaseUrl = settings.RootElement.GetProperty("ApiBaseUrl").GetString()
            ?? throw new InvalidOperationException("ApiBaseUrl is required.");
        _apiClient = new LegacyDesktopApiClient(new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
        CustomerList.ItemsSource = _repository.GetCustomers();
        CustomerList.SelectedIndex = 0;
    }

    private void CustomerChanged(object sender, SelectionChangedEventArgs e)
    {
        _customer = CustomerList.SelectedItem as LegacyCustomer;
        if (_customer is null) return;
        Heading.Text = $"{_customer.Name} Corporate Drawdown";
        FacilitySummary.Text = $"{_customer.Facility} • hard-coded customer workspace";
        LimitText.Text = _customer.Limit.ToString("C0", CultureInfo.GetCultureInfo("en-GB"));
        AvailableText.Text = _customer.Available.ToString("C0", CultureInfo.GetCultureInfo("en-GB"));
        BankAPanel.Visibility = _customer.Code == "BANK_A" ? Visibility.Visible : Visibility.Collapsed;
        BankBPanel.Visibility = _customer.Code == "BANK_B" ? Visibility.Visible : Visibility.Collapsed;
        ResultText.Text = "Select Calculate to call the shared migration API.";
    }

    private async void CalculateClicked(object sender, RoutedEventArgs e)
    {
        if (_customer is null || !decimal.TryParse(AmountText.Text, out var amount)) return;
        var risk = (RiskCategoryText.SelectedItem as ComboBoxItem)?.Content?.ToString();
        var fields = _customer.Code == "BANK_A"
            ? new Dictionary<string, string?> { ["deskCode"] = DeskCodeText.Text }
            : new Dictionary<string, string?> { ["riskCategory"] = risk };
        CalculateButton.IsEnabled = false;
        ResultText.Text = "Calling shared API...";
        try
        {
            var result = await _apiClient.EvaluateAsync(_customer.Code, amount, fields);
            var outcome = result.Outcome;
            var culture = CultureInfo.GetCultureInfo("en-GB");
            ResultText.Text = outcome.Accepted
                ? $"Mode: {result.Policy.Mode}\nProcessor: {result.AuthoritativeProcessor}\nBase fee: {outcome.BaseFee?.ToString("C2", culture)}\nFinal fee: {outcome.FinalFee?.ToString("C2", culture)}\nApprovals: {outcome.RequiredApprovals}\nPolicy: {outcome.ApprovalPolicy}\nRoute: {outcome.IntegrationRoute}"
                : string.Join("\n", outcome.Errors.Select(error => error.Message));
        }
        catch (Exception exception)
        {
            ResultText.Text = $"API unavailable. Start Docker Compose and retry.\n\n{exception.Message}";
        }
        finally
        {
            CalculateButton.IsEnabled = true;
        }
    }
}
