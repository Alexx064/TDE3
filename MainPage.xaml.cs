using GestaoComercialApp.Services;
using GestaoComercialApp.Views;

namespace GestaoComercialApp;

/// <summary>
/// Code-behind do Menu Principal (Requisito 1 da TDE).
/// Responsável por navegar até as páginas de Clientes, Produtos e Compra.
/// </summary>
public partial class MainPage : ContentPage
{
    private readonly DatabaseService _databaseService;

    public MainPage(DatabaseService databaseService)
    {
        InitializeComponent();
        _databaseService = databaseService;
    }

    /// <summary>
    /// Executado sempre que a tela inicial aparece; atualiza os contadores do banco SQLite.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await AtualizarResumoAsync();
    }

    /// <summary>
    /// Consulta a quantidade de registros nas tabelas Cliente, Produto e Compra.
    /// </summary>
    private async Task AtualizarResumoAsync()
    {
        try
        {
            var clientes = await _databaseService.GetClientesAsync();
            var produtos = await _databaseService.GetProdutosAsync();
            var compras = await _databaseService.GetComprasAsync();

            LblQtdClientes.Text = clientes.Count.ToString();
            LblQtdProdutos.Text = produtos.Count.ToString();
            LblQtdCompras.Text = compras.Count.ToString();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao inicializar banco", ex.Message, "OK");
        }
    }

    // Navega para a página de Cadastro de Clientes
    private async void OnIrParaClientesClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync($"///{nameof(ClientesPage)}");
    }

    // Navega para a página de Cadastro de Produtos
    private async void OnIrParaProdutosClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync($"///{nameof(ProdutosPage)}");
    }

    // Navega para a página de Compra e Itens da Compra
    private async void OnIrParaComprasClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync($"///{nameof(ComprasPage)}");
    }

    // Popula o banco com dados iniciais para facilitar testes durante a apresentação
    private async void OnCarregarDadosExemploClicked(object? sender, EventArgs e)
    {
        try
        {
            bool inseriu = await _databaseService.PopularDadosExemploAsync();
            await AtualizarResumoAsync();

            if (inseriu)
            {
                await DisplayAlertAsync(
                    "Dados de Exemplo",
                    "Clientes, Produtos, Compra e Itens de Compra de exemplo foram inseridos no banco SQLite!",
                    "OK");
            }
            else
            {
                await DisplayAlertAsync(
                    "Aviso",
                    "O banco de dados já possui registros cadastrados.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", ex.Message, "OK");
        }
    }
}
